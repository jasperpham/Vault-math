using Oculus.Interaction;
using Oculus.Interaction.Input;
using UnityEngine;
using UnityEngine.XR;

namespace MathVault
{
    public sealed class VaultXR : MonoBehaviour
    {
        [SerializeField] HandVisual leftHand;
        [SerializeField] HandVisual rightHand;
        [SerializeField, Min(0)] float walkSpeed = 1.3f;
        [SerializeField, Range(0, .8f)] float stickDeadZone = .2f;
        [SerializeField] CharacterController body;
        readonly Vector3[] previousTip = new Vector3[2];
        readonly int[] previousSource = new int[2];
        readonly Collider[] pressedKey = new Collider[2];
        readonly bool[] triggerHeld = new bool[2];
        readonly Transform[] controllerHands = new Transform[2];
        readonly Transform[] controllerTips = new Transform[2];
        VaultGame game;
        Camera eyes;
        Material handMaterial;

        public void Begin(VaultGame vault, Camera camera)
        {
            game = vault;
            eyes = camera;
            handMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            handMaterial.color = new Color(.68f,.52f,.38f);
            foreach (var model in FindObjectsByType<OVRControllerHelper>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if (model.gameObject.scene == game.gameObject.scene)
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                        renderer.forceRenderingOff = true;
            foreach (var model in FindObjectsByType<Oculus.Interaction.Input.Visuals.OVRControllerVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if (model.gameObject.scene == game.gameObject.scene)
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                        renderer.forceRenderingOff = true;
        }

        void Update()
        {
            if (!game) return;
            Vector2 stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick,OVRInput.Controller.LTouch);
            var device = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (stick.sqrMagnitude < .001f && device.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 axis))
                stick = axis;
            Vector3 forward = Vector3.ProjectOnPlane(eyes.transform.forward,Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up,forward);
            Vector3 head = transform.InverseTransformPoint(eyes.transform.position);
            body.height = Mathf.Clamp(head.y,.75f,2.15f);
            body.center = new Vector3(head.x,body.height * .5f,head.z);
            Vector3 movement = stick.magnitude > stickDeadZone
                ? Vector3.ClampMagnitude(right * stick.x + forward * stick.y,1) * walkSpeed
                : Vector3.zero;
            body.Move((movement + Vector3.down * .4f) * Time.deltaTime);
        }

        void LateUpdate()
        {
            if (!game) return;
            UpdateHand(0,leftHand,XRNode.LeftHand,OVRInput.Controller.LTouch);
            UpdateHand(1,rightHand,XRNode.RightHand,OVRInput.Controller.RTouch);
        }

        void UpdateHand(int index, HandVisual visual, XRNode node, OVRInput.Controller controller)
        {
            Transform space = game.trackingSpace;
            var device = InputDevices.GetDeviceAtXRNode(node);
            bool hasController = OVRInput.GetControllerPositionTracked(controller);
            Vector3 position = OVRInput.GetLocalControllerPosition(controller);
            Quaternion rotation = OVRInput.GetLocalControllerRotation(controller);
            if (!hasController &&
                device.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 xrPosition) &&
                device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion xrRotation))
            {
                hasController = true;
                position = xrPosition;
                rotation = xrRotation;
            }

            Pose joint = default;
            IHand hand = visual ? visual.Hand : null;
            bool hasHand = visual && visual.isActiveAndEnabled && visual.IsVisible && hand != null &&
                hand.IsConnected && hand.IsTrackedDataValid && hand.GetJointPose(HandJointId.HandIndexTip,out joint);
            int source = hasHand ? 1 : hasController ? 2 : 0;
            Vector3 tip = joint.position;
            if (source == 2)
            {
                if (!controllerHands[index]) BuildControllerHand(index);
                controllerHands[index].gameObject.SetActive(true);
                controllerHands[index].SetPositionAndRotation(space.TransformPoint(position),space.rotation * rotation);
                tip = controllerTips[index].position;
            }
            else if (controllerHands[index]) controllerHands[index].gameObject.SetActive(false);

            if (source != previousSource[index]) pressedKey[index] = null;
            bool poked = false;
            if (source != 0 && previousSource[index] == source)
            {
                if (pressedKey[index] is BoxCollider key)
                {
                    Vector3 localTip = key.transform.InverseTransformPoint(tip) - key.center;
                    Vector3 half = key.size * .5f;
                    if (Mathf.Abs(localTip.x) <= half.x + .008f && Mathf.Abs(localTip.y) <= half.y + .008f &&
                        localTip.z >= -half.z - .024f && localTip.z <= half.z + .04f)
                        game.HoldKey(key);
                    else pressedKey[index] = null;
                }
                if (!pressedKey[index])
                {
                    pressedKey[index] = game.Poke(previousTip[index],tip);
                    poked = pressedKey[index];
                }
            }

            bool trigger = hasController && (OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger,controller) ||
                (device.TryGetFeatureValue(CommonUsages.triggerButton,out bool pressed) && pressed));
            if (trigger && !triggerHeld[index] && !poked && !pressedKey[index])
                game.Aim(new Ray(space.TransformPoint(position),space.rotation * rotation * Vector3.forward),true);
            triggerHeld[index] = trigger;
            previousTip[index] = tip;
            previousSource[index] = source;
        }

        void BuildControllerHand(int index)
        {
            var hand = new GameObject(index == 0 ? "Left controller hand" : "Right controller hand").transform;
            hand.SetParent(transform,false);
            controllerHands[index] = hand;
            float side = index == 0 ? -1 : 1;
            Part(hand,new Vector3(0,-.022f,.028f),new Vector3(.077f,.034f,.085f));
            Part(hand,new Vector3(side * .024f,-.020f,.089f),new Vector3(.017f,.019f,.064f));
            Part(hand,new Vector3(side * .024f,-.020f,.125f),new Vector3(.016f,.017f,.028f));
            for (int finger = 0; finger < 3; finger++)
            {
                float x = side * (.006f - finger * .018f);
                Part(hand,new Vector3(x,-.029f,.070f),new Vector3(.015f,.032f,.044f - finger * .004f));
            }
            Part(hand,new Vector3(side * .042f,-.032f,.028f),new Vector3(.028f,.026f,.044f));
            controllerTips[index] = new GameObject("Index fingertip").transform;
            controllerTips[index].SetParent(hand,false);
            controllerTips[index].localPosition = new Vector3(side * .024f,-.020f,.139f);
        }

        void Part(Transform parent, Vector3 position, Vector3 scale)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            piece.GetComponent<Collider>().enabled = false;
            Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(parent,false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = handMaterial;
        }

        public void Reposition(Vector3 position)
        {
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
            for (int index = 0; index < previousSource.Length; index++)
            {
                previousSource[index] = 0;
                pressedKey[index] = null;
            }
        }

        void OnDestroy()
        {
            if (handMaterial) Destroy(handMaterial);
        }
    }
}



