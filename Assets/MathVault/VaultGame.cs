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

        readonly XRNode[] hands = { XRNode.LeftHand, XRNode.RightHand };
        readonly bool[] triggerHeld = new bool[2];
        readonly bool[] hadTip = new bool[2];
        readonly Vector3[] priorTip = new Vector3[2];
        readonly float[] keyRelease = new float[12];
        readonly Vector3[] keyRest = new Vector3[12];
        readonly LineRenderer[] rays = new LineRenderer[2];
        int level, correct, left, right;
        string entry = "";
        bool transitioning, finished;
        bool desktop;

        void Start()
        {
            if (trackingOrigin)
            {
                var displays = new List<XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displays);
                if (!displays.Exists(display => display.running))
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
            for (int index = 0; index < Keypad.Length; index++)
            {
                keys.Add(Buttons[index], Keypad[index]);
                if (KeyTravel[index]) keyRest[index] = KeyTravel[index].localPosition;
            }
            for (int index = 0; index < rays.Length; index++)
            {
                var source = new GameObject(hands[index] + " aim");
                source.transform.SetParent(transform);
                var ray = source.AddComponent<LineRenderer>();
                ray.material = Green;
                ray.positionCount = 2;
                ray.startWidth = .003f;
                ray.endWidth = .001f;
                ray.enabled = false;
                rays[index] = ray;
            }

            Answer.Show("");
            NextProblem();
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
            int maximum = (level + 1) * 5;
            int previousLeft = left, previousRight = right;
            do
            {
                left = Random.Range(0, maximum + 1);
                right = Random.Range(0, maximum + 1);
            } while (left == previousLeft && right == previousRight && (level > 0 || correct > 0));
            Problem.Show($"{left}+{right}=?");
        }

        public void Press(int key)
        {
            int index = System.Array.IndexOf(Keypad,key);
            if (index >= 0) keyRelease[index] = Time.time + .095f;
            if (transitioning || finished) return;
            if (key >= 0 && key <= 9)
            {
                if (entry == "0") entry = "";
                if (entry.Length < 2) entry += key;
            }
            else if (key == -1 && entry.Length > 0)
            {
                entry = entry[..^1];
            }
            else if (key == -2 && int.TryParse(entry, out int value))
            {
                entry = "";
                if (value == left + right)
                {
                    Lamps[correct++].sharedMaterial = Green;
                    if (correct == Lamps.Length)
                    {
                        Quadrants[level].sharedMaterial = Green;
                        StartCoroutine(Advance());
                    }
                    else NextProblem();
                }
                else
                {
                    StartCoroutine(Retry());
                    return;
                }
            }
            Answer.Show(entry);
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
                finished = true;
                Problem.Show("OPEN");
                const float duration = 2.4f;
                for (float time = 0; time < duration; time += Time.deltaTime)
                {
                    Hinge.localRotation = Quaternion.Euler(0, -105 * Mathf.SmoothStep(0, 1, time / duration), 0);
                    yield return null;
                }
                Hinge.localRotation = Quaternion.Euler(0, -105, 0);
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
            if (!rays[0]) return;
            for (int index = 0; index < hands.Length; index++) UpdateHand(index);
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

        void UpdateHand(int index)
        {
            InputDevice hand = InputDevices.GetDeviceAtXRNode(hands[index]);
            var line = rays[index];
            if (!trackingOrigin || !hand.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) ||
                !hand.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            {
                line.enabled = false;
                triggerHeld[index] = false;
                hadTip[index] = false;
                return;
            }
            hand.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed);
            Transform space = trackingSpace ? trackingSpace : trackingOrigin;
            var ray = new Ray(space.TransformPoint(position), space.rotation * rotation * Vector3.forward);
            // The tip sits ahead of the tracked grip so the key can be pressed with the controller.
            Vector3 tip = ray.GetPoint(.10f);
            bool poked = hadTip[index] && Poke(priorTip[index], tip);
            priorTip[index] = tip;
            hadTip[index] = true;
            float distance = Aim(ray, !poked && pressed && !triggerHeld[index]);
            triggerHeld[index] = pressed;
            line.enabled = true;
            line.SetPosition(0, ray.origin);
            line.SetPosition(1, ray.GetPoint(distance));
        }

        bool Poke(Vector3 previous, Vector3 tip)
        {
            Vector3 travel = tip - previous;
            float distance = travel.magnitude;
            if (distance < .001f || distance > .20f) return false;
            var ray = new Ray(previous,travel / distance);
            foreach (RaycastHit hit in SortedHits(ray, distance))
            {
                if (keys.TryGetValue(hit.collider,out int key) &&
                    Vector3.Dot(ray.direction,hit.collider.transform.forward) > .35f &&
                    Vector3.Dot(hit.normal,-hit.collider.transform.forward) > .7f)
                {
                    Press(key);
                    return true;
                }
                if (hit.collider.transform.IsChildOf(transform)) return false;
            }
            return false;
        }

        float Aim(Ray ray, bool select)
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
            origin.position += new Vector3(offset.x, 0, offset.z);
            if (desktop) origin.rotation = Quaternion.identity;
        }
    }
}





