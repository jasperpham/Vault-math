using System.Collections.Generic;
using UnityEngine;

namespace MathVault
{
    [System.Serializable]
    internal sealed class VaultDisplay
    {
        // a–g are the seven calculator segments. h–l supply operators and punctuation.
        static readonly string[] Digits = { "abcdef", "bc", "abdeg", "abcdg", "bcfg",
            "acdfg", "acdefg", "abc", "abcdefg", "abcdfg" };
        static readonly Dictionary<char, string> Symbols = new()
        {
            ['+'] = "ghi", ['-'] = "g", ['='] = "jk", ['?'] = "abgl",
            ['O'] = "abcdef", ['P'] = "abefg", ['E'] = "adefg", ['N'] = "bcefm"
        };
        static readonly Vector4[] Lines =
        {
            new(-.27f,.49f,.27f,.49f), new(.326f,.397f,.326f,.087f),
            new(.326f,-.087f,.326f,-.397f), new(-.27f,-.49f,.27f,-.49f),
            new(-.326f,-.087f,-.326f,-.397f), new(-.326f,.397f,-.326f,.087f),
            new(-.27f,0,.27f,0), new(0,.075f,0,.26f), new(0,-.075f,0,-.26f),
            new(-.23f,.135f,.23f,.135f), new(-.23f,-.135f,.23f,-.135f),
            new(-.072f,-.478f,-.072f,-.435f), new(-.26f,.39f,.26f,-.39f)
        };

        [SerializeField] Renderer[] segments;
        [SerializeField] Material lit, unlit;
        [SerializeField] int count;
        [SerializeField] bool alignRight;
        [SerializeField] MeshFilter displayMesh;
        [SerializeField] int[] segmentTriangles, segmentStarts;
        Mesh activeMesh;
        List<int>[] drawTriangles;
        static Mesh segmentMesh;

        public VaultDisplay(Transform mount, int count, float size, Material lit, Material screen, bool alignRight = false)
        {
            this.count = count;
            this.lit = lit;
            this.alignRight = alignRight;
            if (screen)
            {
                Color idle = Color.Lerp(screen.color,lit.color,.11f);
                unlit = new Material(lit) { name = lit.name + " (unlit)", color = idle };
                unlit.SetColor("_EmissionColor", idle * .12f);
            }
            segments = new Renderer[count * Lines.Length];
            for (int column = 0; column < count; column++)
            {
                float x = (column - (count - 1) * .5f) * size;
                var glyph = VaultRoom.Child(mount, "Digit position", new Vector3(x,0,0));
                for (int i = 0; i < Lines.Length; i++)
                {
                    Vector4 line = Lines[i];
                    segments[column * Lines.Length + i] = Stroke(glyph,new Vector2(line.x,line.y) * size,
                        new Vector2(line.z,line.w) * size, (screen ? .115f : .083f) * size, lit, screen);
                }
            }
            Show("");
        }

        public void Show(string text)
        {
            int start = alignRight ? count - text.Length : (count - text.Length) / 2;
            if (displayMesh)
            {
                ShowMesh(text,start);
                return;
            }
            int stride = segments.Length / count;
            for (int column = 0; column < count; column++)
            {
                int index = column - start;
                char token = index >= 0 && index < text.Length ? text[index] : ' ';
                string mask = Mask(token);
                for (int i = 0; i < stride; i++)
                {
                    bool active = mask.IndexOf((char)('a' + i)) >= 0;
                    Renderer segment = segments[column * stride + i];
                    segment.enabled = active || (unlit && i < 7);
                    segment.sharedMaterial = active ? lit : unlit;
                }
            }
        }

        static string Mask(char token) => token is >= '0' and <= '9' ? Digits[token - '0'] :
            Symbols.TryGetValue(token,out string symbol) ? symbol : "";

        void ShowMesh(string text, int start)
        {
            if (!activeMesh)
            {
                activeMesh = Application.isPlaying ? displayMesh.mesh : displayMesh.sharedMesh;
                if (Application.isPlaying) activeMesh.MarkDynamic();
                drawTriangles = new[] { new List<int>(), new List<int>() };
            }
            foreach (var indices in drawTriangles) indices.Clear();
            int stride = (segmentStarts.Length - 1) / count;
            for (int column = 0; column < count; column++)
            {
                int index = column - start;
                string mask = index >= 0 && index < text.Length ? Mask(text[index]) : "";
                for (int i = 0; i < stride; i++)
                {
                    bool illuminated = mask.IndexOf((char)('a' + i)) >= 0;
                    if (!illuminated && i >= 7) continue;
                    List<int> indices = drawTriangles[illuminated ? 0 : 1];
                    int segment = column * stride + i;
                    for (int triangle = segmentStarts[segment]; triangle < segmentStarts[segment + 1]; triangle++)
                        indices.Add(segmentTriangles[triangle]);
                }
            }
            for (int i = 0; i < drawTriangles.Length; i++) activeMesh.SetTriangles(drawTriangles[i],i,false);
        }

#if UNITY_EDITOR
        internal void Compact()
        {
            if (displayMesh) return;
            Transform mount = segments[0].transform.parent.parent;
            var cells = new HashSet<GameObject>();
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            segmentStarts = new int[segments.Length + 1];
            for (int i = 0; i < segments.Length; i++)
            {
                Renderer segment = segments[i];
                var mesh = segment.GetComponent<MeshFilter>().sharedMesh;
                Matrix4x4 toMount = mount.worldToLocalMatrix * segment.localToWorldMatrix;
                int offset = vertices.Count;
                foreach (Vector3 vertex in mesh.vertices) vertices.Add(toMount.MultiplyPoint3x4(vertex));
                segmentStarts[i] = indices.Count;
                foreach (int index in mesh.triangles) indices.Add(offset + index);
                cells.Add(segment.transform.parent.gameObject);
            }
            segmentStarts[segments.Length] = indices.Count;
            segmentTriangles = indices.ToArray();
            var display = new Mesh { name = mount.name, subMeshCount = 2 };
            display.SetVertices(vertices);
            display.SetTriangles(segmentTriangles,0,false);
            display.RecalculateNormals();
            display.RecalculateBounds();
            displayMesh = mount.gameObject.AddComponent<MeshFilter>();
            displayMesh.sharedMesh = display;
            mount.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] {lit,unlit};
            segments = System.Array.Empty<Renderer>();
            foreach (GameObject cell in cells) Object.DestroyImmediate(cell);
        }
#endif

        internal static Renderer Stroke(Transform parent, Vector2 start, Vector2 end, float thickness, Material material, bool tapered = false)
        {
            Vector2 mid = (start + end) / 2;
            Vector2 direction = end - start;
            var part = VaultRoom.Box(parent,"Segment",new Vector3(mid.x,mid.y,0),
                new Vector3(direction.magnitude + thickness * .5f,thickness,.002f),material,false);
            part.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x) * Mathf.Rad2Deg);
            if (tapered)
            {
                if (!segmentMesh) segmentMesh = MakeSegmentMesh();
                part.GetComponent<MeshFilter>().sharedMesh = segmentMesh;
            }
            return part.GetComponent<Renderer>();
        }
        static Mesh MakeSegmentMesh()
        {
            Vector3[] vertices =
            {
                new(-.50f,0,0), new(-.38f,.5f,0), new(.38f,.5f,0),
                new(.50f,0,0), new(.38f,-.5f,0), new(-.38f,-.5f,0)
            };
            var mesh = new Mesh
            {
                name = "Tapered display segment",
                vertices = vertices,
                triangles = new[] {0,1,2,0,2,3,0,3,4,0,4,5}
            };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}


