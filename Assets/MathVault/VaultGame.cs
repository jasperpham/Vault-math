using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace MathVault
{
    public sealed class VaultGame : MonoBehaviour
    {
        [Tooltip("Optional Meta Building Blocks rig root, positioned at floor level.")]
        public Transform trackingOrigin;
        [Tooltip("TrackingSpace under a Meta Camera Rig. If empty, use the rig root.")]
        public Transform trackingSpace;
        [Tooltip("Optional tracked camera on the Meta Building Blocks rig.")]
        public Camera playerCamera;

        static readonly int[] Keypad = { 7, 8, 9, 4, 5, 6, 1, 2, 3, -1, 0, -2 };
        [SerializeField] internal Collider[] Buttons = new Collider[12];
        [SerializeField] internal Transform[] KeyTravel = new Transform[12];
        [SerializeField] internal Renderer[] Quadrants = new Renderer[4];
        [SerializeField] internal Renderer[] Lamps = new Renderer[5];
        [SerializeField] internal VaultDisplay Problem, Answer;
        [SerializeField] internal Transform Hinge;
        [SerializeField] internal Material Red, Green, Off;
        [SerializeField] Transform annexArrival;
        readonly Dictionary<Collider, int> keys = new();

        [SerializeField] VaultXR xr;
        [SerializeField] int[] maximumOperands = { 5, 10, 15, 20 };
        [SerializeField, Min(1)] float timeLimitSeconds = 150;
        const int WrongAnswerLimit = 5;
        readonly float[] keyRelease = new float[12];
        readonly Vector3[] keyRest = new Vector3[12];
        int level, correct, left, right;
        int wrongAnswers;
        int displayedSeconds;
        string entry = "";
        bool transitioning, finished, lockedOut, timerStarted, subtraction;
        double deadline, retryAvailableAt;
        bool desktop;
        [System.NonSerialized] bool ready;
        Transform treasure;
        VaultAudio feedback;
        VaultRunPanel runPanel;

        void Start()
        {
            if (trackingOrigin)
            {
                var displays = new List<XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displays);
                if (!displays.Exists(display => display.running) &&
                    UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager?.activeLoader == null)
                {
                    trackingOrigin.gameObject.SetActive(false);
                    trackingOrigin = null;
                    playerCamera = null;
                }
            }
            if (!playerCamera) playerCamera = Camera.main;
            if (!playerCamera)
            {
                var view = new GameObject("Desktop preview camera");
                view.tag = "MainCamera";
                playerCamera = view.AddComponent<Camera>();
                view.AddComponent<AudioListener>();
                view.transform.SetPositionAndRotation(new Vector3(0, 1.58f, -1.64f),
                    Quaternion.Euler(18, 0, 0));
                playerCamera.fieldOfView = 72;
            }

            desktop = !trackingOrigin;
            if (!Hinge) BuildRoom();
            treasure = new VaultRoom(this).BuildTreasure();
            treasure.gameObject.SetActive(false);
            feedback = new VaultAudio(transform, transform.Find("Calculator podium"), Hinge);
            runPanel = new VaultRunPanel(transform);
            for (int index = 0; index < Keypad.Length; index++)
            {
                keys.Add(Buttons[index], Keypad[index]);
                if (KeyTravel[index]) keyRest[index] = KeyTravel[index].localPosition;
            }
            if (!desktop && xr) xr.Begin(this, playerCamera);

            Answer.Show("");
            NextProblem();
            ready = true;
        }

        public void BuildRoom()
        {
            new VaultRoom(this).Build();
            Problem.Show("0+0=?");
            Answer.Show("00");
            annexArrival = VaultRoom.Child(transform,"Annex arrival",new Vector3(0,0,3.2f));
        }

#if UNITY_EDITOR
        public void CompactDisplayMeshes()
        {
            Problem.Compact();
            Answer.Compact();
            Problem.Show("0+0=?");
            Answer.Show("00");
        }
#endif

        void NextProblem()
        {
            int maximum = maximumOperands != null && level < maximumOperands.Length
                ? Mathf.Clamp(maximumOperands[level],0,49) : (level + 1) * 5;
            subtraction = (level * Lamps.Length + correct) % 2 == 1;
            left = Random.Range(0, maximum + 1);
            right = Random.Range(0, maximum + 1);
            if (subtraction && right > left) (left, right) = (right, left);
            Problem.Show($"{left}{(subtraction ? '-' : '+')}{right}=?");
        }

        public void Press(int key)
        {
            int index = System.Array.IndexOf(Keypad,key);
            if (!ready || index < 0) return;
            keyRelease[index] = Time.time + .095f;
            feedback.KeyPress();
            CheckDeadline();
            if (lockedOut)
            {
                if (key == -2 && Time.timeAsDouble >= retryAvailableAt) ResetRun();
                return;
            }
            if (transitioning || finished) return;
            if (key == -2)
            {
                SubmitAnswer();
                return;
            }
            if (key == -1 && entry.Length > 0)
                entry = entry[..^1];
            if (key >= 0 && key <= 9 && (entry.Length < 2 || entry == "0"))
            {
                if (!timerStarted)
                {
                    timerStarted = true;
                    deadline = Time.timeAsDouble + timeLimitSeconds;
                    RefreshRunPanel();
                }
                entry = entry == "0" ? key.ToString() : entry + key;
            }
            Answer.Show(entry);
        }

        void SubmitAnswer()
        {
            if (!int.TryParse(entry,out int value)) return;
            entry = "";
            int solution = subtraction ? left - right : left + right;
            if (value != solution)
            {
                wrongAnswers++;
                if (wrongAnswers >= WrongAnswerLimit)
                    LockOut("5 WRONG ANSWERS");
                else
                {
                    RefreshRunPanel();
                    feedback.IncorrectAnswer();
                    StartCoroutine(Retry());
                }
                return;
            }

            Answer.Show("");
            Lamps[correct].sharedMaterial = Green;
            correct++;
            feedback.CorrectAnswer();
            if (correct < Lamps.Length)
            {
                NextProblem();
                return;
            }
            Quadrants[level].sharedMaterial = Green;
            if (level == Quadrants.Length - 1)
            {
                // The last answer wins even while the door animation is still pending.
                finished = true;
                runPanel.Hide();
            }
            StartCoroutine(Advance());
        }

        void CheckDeadline()
        {
            if (!timerStarted || finished || lockedOut) return;
            if (Time.timeAsDouble >= deadline)
                LockOut("TIME EXPIRED");
            else if (RemainingSeconds() != displayedSeconds)
                RefreshRunPanel();
        }

        int RemainingSeconds() => Mathf.CeilToInt((float)(deadline - Time.timeAsDouble));

        void RefreshRunPanel()
        {
            displayedSeconds = RemainingSeconds();
            runPanel.UpdateCountdown(displayedSeconds, wrongAnswers, WrongAnswerLimit);
        }

        void LockOut(string reason)
        {
            lockedOut = true;
            retryAvailableAt = Time.timeAsDouble + .9;
            StopAllCoroutines();
            transitioning = false;
            entry = "";
            Problem.Show("");
            Answer.Show("--");
            foreach (Renderer lamp in Lamps) lamp.sharedMaterial = Red;
            foreach (Renderer quadrant in Quadrants) quadrant.sharedMaterial = Red;
            runPanel.ShowLockout(reason);
            feedback.SecurityAlarm();
        }

        void ResetRun()
        {
            lockedOut = timerStarted = false;
            level = correct = wrongAnswers = 0;
            entry = "";
            foreach (Renderer lamp in Lamps) lamp.sharedMaterial = Off;
            foreach (Renderer quadrant in Quadrants) quadrant.sharedMaterial = Red;
            runPanel.Hide();
            Answer.Show("");
            NextProblem();
        }

        IEnumerator Retry()
        {
            transitioning = true;
            Answer.Show("--");
            yield return new WaitForSeconds(.45f);
            Answer.Show(entry);
            transitioning = false;
        }

        IEnumerator Advance()
        {
            transitioning = true;
            yield return new WaitForSeconds(.65f);
            level++;
            if (level == Quadrants.Length)
            {
                Problem.Show("OPEN");
                treasure.gameObject.SetActive(true);
                feedback.OpenDoor();
                const float duration = VaultAudio.DoorDuration;
                for (float time = 0; time < duration; time += Time.deltaTime)
                {
                    Hinge.localRotation = Quaternion.Euler(0, -105 * Mathf.SmoothStep(0, 1, time / duration), 0);
                    yield return null;
                }
                Hinge.localRotation = Quaternion.Euler(0, -105, 0);
                feedback.RevealTreasure();
            }
            else
            {
                correct = 0;
                foreach (Renderer lamp in Lamps) lamp.sharedMaterial = Off;
                NextProblem();
            }
            transitioning = false;
        }

        void Update()
        {
            if (!ready) return;
            CheckDeadline();
            for (int index = 0; index < KeyTravel.Length; index++)
            {
                Transform cap = KeyTravel[index];
                if (!cap) continue;
                float travel = Time.time < keyRelease[index] ? .018f : 0;
                Vector3 target = keyRest[index] + Vector3.forward * travel;
                cap.localPosition = Vector3.MoveTowards(cap.localPosition,target,Time.deltaTime * .33f);
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!desktop) return;
            for (int digit = 0; digit < 10; digit++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + digit) || Input.GetKeyDown(KeyCode.Keypad0 + digit))
                    Press(digit);
            if (Input.GetKeyDown(KeyCode.Backspace)) Press(-1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Press(-2);
            if (Input.GetMouseButtonDown(0)) Aim(playerCamera.ScreenPointToRay(Input.mousePosition), true);
            if (finished && !transitioning && Input.GetKeyDown(KeyCode.Space)) VisitAnnex();
#elif ENABLE_INPUT_SYSTEM
            if (!desktop) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (keyboard != null)
            {
                for (int digit = 0; digit < 10; digit++)
                    if (keyboard[UnityEngine.InputSystem.Key.Digit0 + digit].wasPressedThisFrame ||
                        keyboard[UnityEngine.InputSystem.Key.Numpad0 + digit].wasPressedThisFrame)
                        Press(digit);
                if (keyboard.backspaceKey.wasPressedThisFrame) Press(-1);
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Press(-2);
                if (finished && !transitioning && keyboard.spaceKey.wasPressedThisFrame) VisitAnnex();
            }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                Aim(playerCamera.ScreenPointToRay(mouse.position.ReadValue()), true);
#endif
        }

        internal Collider Poke(Vector3 previous, Vector3 tip)
        {
            Vector3 travel = tip - previous;
            float distance = travel.magnitude;
            if (distance < .0001f || distance > .20f) return null;
            var ray = new Ray(previous,travel / distance);
            foreach (RaycastHit hit in SortedHits(ray, distance))
            {
                if (keys.TryGetValue(hit.collider,out int key) &&
                    Vector3.Dot(ray.direction,hit.collider.transform.forward) > .15f &&
                    Vector3.Dot(hit.normal,-hit.collider.transform.forward) > .7f)
                {
                    Press(key);
                    return hit.collider;
                }
                if (hit.collider.transform.IsChildOf(transform)) return null;
            }
            return null;
        }

        internal void HoldKey(Collider key)
        {
            if (!keys.TryGetValue(key,out int digit)) return;
            int index = System.Array.IndexOf(Keypad,digit);
            keyRelease[index] = Time.time + .04f;
        }

        internal float Aim(Ray ray, bool select)
        {
            foreach (RaycastHit hit in SortedHits(ray))
            {
                if (keys.TryGetValue(hit.collider, out int key))
                {
                    if (select) Press(key);
                    return hit.distance;
                }
                if (hit.collider.transform.IsChildOf(transform))
                {
                    if (select && finished && !transitioning && hit.collider.gameObject.name == "Annex floor")
                        VisitAnnex();
                    return hit.distance;
                }
            }
            return 8;
        }

        static RaycastHit[] SortedHits(Ray ray, float distance = 8)
        {
            var hits = Physics.RaycastAll(ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            return hits;
        }

        void VisitAnnex()
        {
            Transform origin = desktop ? playerCamera.transform : trackingOrigin;
            if (!origin) return;
            Vector3 target = annexArrival.position;
            Vector3 offset = target - playerCamera.transform.position;
            if (!desktop && xr) xr.Reposition(origin.position + new Vector3(offset.x,0,offset.z));
            else origin.position += new Vector3(offset.x,0,offset.z);
            if (desktop) origin.LookAt(treasure.TransformPoint(Vector3.up * .70f));
        }

        void OnDestroy() => feedback?.Dispose();
    }
}







