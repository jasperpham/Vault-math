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
        [SerializeField, Min(0)] float walkSpeed = .75f;
        [SerializeField, Range(0, .8f)] float stickDeadZone = .25f;
        [SerializeField] CharacterController body;
        readonly Vector3[] previousTip = new Vector3[2];
        readonly int[] previousSource = new int[2];
        readonly Collider[] pressedKey = new Collider[2];
        readonly bool[] triggerHeld = new bool[2];
        VaultGame game;
        Camera eyes;

        public void Begin(VaultGame vault, Camera camera)
        {
            game = vault;
            eyes = camera;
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
            float strength = Mathf.InverseLerp(stickDeadZone,1f,stick.magnitude);
            float speed = walkSpeed * strength * strength;
            Vector2 direction = stick.normalized;
            Vector3 movement = (right * direction.x + forward * direction.y) * speed;
            Transform room = game.transform;
            Vector3 roomHead = room.InverseTransformPoint(eyes.transform.position);
            float floorHeight = room.InverseTransformPoint(transform.position).y;
            if (floorHeight < -.15f || Mathf.Abs(roomHead.x) > 1.8f ||
                roomHead.z < -1.83f || roomHead.z > 4.47f)
            {
                Vector3 headOffset = eyes.transform.position - transform.position;
                headOffset.y = 0;
                Reposition(room.TransformPoint(new Vector3(0,0,-1.02f)) - headOffset);
                return;
            }

            Vector3 step = room.InverseTransformVector(movement * Time.deltaTime);
            float x = Mathf.Clamp(roomHead.x + step.x,Mathf.Min(roomHead.x,-1.56f),Mathf.Max(roomHead.x,1.56f));
            float z = Mathf.Clamp(roomHead.z + step.z,Mathf.Min(roomHead.z,-1.59f),Mathf.Max(roomHead.z,4.23f));
            Vector3 boundedStep = room.TransformVector(new Vector3(x - roomHead.x,0,z - roomHead.z));
            if (body.isGrounded) boundedStep += Vector3.down * (.4f * Time.deltaTime);
            body.Move(boundedStep);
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
            int source = hasHand ? 1 : 0;
            Vector3 tip = joint.position;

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

    }
}



