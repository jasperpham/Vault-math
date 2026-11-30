using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MathVault
{
    internal static class VaultMeshLayout
    {
        public static void Compact(VaultGame game)
        {
            Transform root = game.transform;
            if (root.Find("Room shell")) return;

            game.CompactDisplayMeshes();
            Transform shell = new GameObject("Room shell").transform;
            shell.SetParent(root,false);
            MoveGeometry(shell, Children(root,"Vault floor","Ceiling","Rear wall","Annex end wall",
                "Side wall","Base rail","Upper conduit","Bulkhead side","Bulkhead top","Recessed jamb",
                "Lamp socket","Light housing","Diffuser","Hinge mount"));

            Transform face = root.Find("Vault hinge/Circular steel door/Door face");
            Transform detail = new GameObject("Door trim").transform;
            detail.SetParent(face,false);
            var tabs = face.Cast<Transform>().Where(t => t.name.StartsWith("Locking tab ",System.StringComparison.Ordinal));
            MoveGeometry(detail, Children(face,"Display bezel","Problem glass").Concat(tabs).ToArray());

            Transform podium = root.Find("Calculator podium");
            MoveGeometry(podium,Children(podium,"Foot","Stem","Neck"));
            Transform deck = podium.Find("Sloped control deck");
            MoveGeometry(deck,Children(deck,"Ivory case","Inset face","Smoked answer screen"));

            var bindings = new SerializedObject(game);
            SerializedProperty buttons = bindings.FindProperty("Buttons");
            for (int i = 0; i < buttons.arraySize; i++)
            {
                var property = buttons.GetArrayElementAtIndex(i);
                var oldCollider = (BoxCollider)property.objectReferenceValue;
                Transform key = oldCollider.transform.parent;
                Transform legend = key.Find("Key legend");
                MoveGeometry(key,new[] {oldCollider.transform,legend});
                property.objectReferenceValue = key.GetComponent<BoxCollider>();
            }
            bindings.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform[] Children(Transform parent, params string[] names) =>
            parent.Cast<Transform>().Where(t => names.Contains(t.name)).ToArray();

        static void MoveGeometry(Transform target, Transform[] pieces)
        {
            Matrix4x4 inverse = target.worldToLocalMatrix;
            var groups = new Dictionary<Material,List<CombineInstance>>();

            foreach (Transform piece in pieces)
            {
                foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!renderer.enabled) continue;
                    Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    Material[] materials = renderer.sharedMaterials;
                    for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                    {
                        Material material = materials[submesh];
                        if (!groups.TryGetValue(material,out var group))
                        {
                            group = new List<CombineInstance>();
                            groups.Add(material,group);
                        }
                        group.Add(new CombineInstance
                        {
                            mesh = mesh,
                            subMeshIndex = submesh,
                            transform = inverse * renderer.localToWorldMatrix
                        });
                    }
                }

                foreach (BoxCollider source in piece.GetComponentsInChildren<BoxCollider>())
                {
                    if (!source.enabled) continue;
                    Matrix4x4 transform = inverse * source.transform.localToWorldMatrix;
                    var box = target.gameObject.AddComponent<BoxCollider>();
                    box.center = transform.MultiplyPoint3x4(source.center);
                    box.size = Abs(transform.MultiplyVector(Vector3.right * source.size.x)) +
                        Abs(transform.MultiplyVector(Vector3.up * source.size.y)) +
                        Abs(transform.MultiplyVector(Vector3.forward * source.size.z));
                    box.isTrigger = source.isTrigger;
                    box.sharedMaterial = source.sharedMaterial;
                }
            }

            var slices = new List<CombineInstance>();
            foreach (List<CombineInstance> group in groups.Values)
            {
                var part = new Mesh();
                part.CombineMeshes(group.ToArray());
                slices.Add(new CombineInstance { mesh = part });
            }
            var combined = new Mesh { name = target.name };
            combined.CombineMeshes(slices.ToArray(),false,false);
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = combined;
            target.gameObject.AddComponent<MeshRenderer>().sharedMaterials = groups.Keys.ToArray();
            foreach (var slice in slices) Object.DestroyImmediate(slice.mesh);
            foreach (Transform piece in pieces) Object.DestroyImmediate(piece.gameObject);
        }

        static Vector3 Abs(Vector3 vector) =>
            new(Mathf.Abs(vector.x),Mathf.Abs(vector.y),Mathf.Abs(vector.z));
    }
}

