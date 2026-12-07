using UnityEngine;
using UnityEngine.Rendering;

namespace MathVault
{
    internal sealed class VaultRoom
    {
        readonly VaultGame game;
        readonly Transform room;
        Material wall, floor, steel, dark, trim, cream, ink, screen, amber, phosphor, white;
        public VaultRoom(VaultGame game)
        {
            this.game = game;
            room = game.transform;
        }

        public void Build()
        {
            wall = Paint("Painted concrete", 0x36444A);
            floor = Paint("Floor panels", 0x30393E);
            steel = Paint("Slate steel", 0x44565D, .26f);
            dark = Paint("Blackened steel", 0x181F24, .35f);
            trim = Paint("Edge trim", 0x788C91, .28f);
            cream = Paint("Ivory ABS", 0xCDC39E);
            ink = Paint("Key legends", 0x151713, glow: .16f);
            screen = Paint("Smoked display glass", 0x081716);
            amber = Paint("Answer segments", 0xFF8654, glow: 2f);
            phosphor = Paint("Problem segments", 0x85FFB0, glow: 2f);
            white = Paint("Overhead diffuser", 0xCFEEFC, glow: 2f);
            game.Red = Paint("Locked", 0xC63232, .28f, .65f);
            game.Green = Paint("Unlocked", 0x34DC76, .25f, .85f);
            game.Off = Paint("Unlit progress lamp", 0x252D30, .3f);
            Architecture();
            Door();
            Podium();
        }

        internal Transform BuildTreasure()
        {
            Transform treasure = Child(room, "Vault treasure", new(0,0,3.91f));
            Material stone = Paint("Charcoal plinth", 0x283238);
            Material wood = Paint("Dark walnut", 0x613823);
            Material lining = Paint("Burgundy velvet", 0x541C29);
            Material brass = Paint("Aged brass", 0xB47B34, .48f);
            Material gold = Paint("Treasure gold", 0xFBC650, .42f, .18f);

            Box(treasure,"Plinth foot",new(0,.05f,0),new(1.18f,.10f,.75f),stone,false);
            Box(treasure,"Plinth",new(0,.21f,0),new(1.04f,.32f,.66f),stone);
            Box(treasure,"Brass edge",new(0,.38f,0),new(1.18f,.035f,.75f),brass,false);
            Box(treasure,"Plinth top",new(0,.42f,0),new(1.14f,.055f,.72f),stone,false);

            Transform chest = Child(treasure,"Open treasure chest",new(0,.45f,0));
            Box(chest,"Chest base",new(0,.045f,0),new(.88f,.09f,.51f),wood,false);
            Box(chest,"Velvet lining",new(0,.10f,0),new(.79f,.035f,.43f),lining,false);
            foreach (int side in new[] { -1, 1 })
            {
                Box(chest,"Chest side",new(side * .42f,.15f,0),new(.045f,.23f,.51f),wood,false);
                Box(chest,"Chest panel",new(0,.15f,side * .235f),new(.82f,.23f,.045f),wood,false);
                Box(chest,"Brass rim",new(0,.27f,side * .235f),new(.89f,.022f,.048f),brass,false);
                Box(chest,"Brass strap",new(side * .29f,.15f,-.26f),new(.055f,.215f,.015f),brass,false);
            }

            Transform lid = Child(chest,"Open lid",new(0,.27f,.24f));
            lid.localRotation = Quaternion.Euler(68,0,0);
            Box(lid,"Lid panel",new(0,0,-.24f),new(.89f,.065f,.50f),wood,false);
            Box(lid,"Lid lining",new(0,-.04f,-.24f),new(.76f,.018f,.39f),lining,false);
            Box(lid,"Lid brass rim",new(0,0,-.49f),new(.9f,.072f,.033f),brass,false);
            Box(chest,"Lock plate",new(0,.20f,-.268f),new(.10f,.108f,.018f),brass,false);
            Box(chest,"Keyhole",new(0,.20f,-.28f),new(.017f,.036f,.006f),lining,false);

            for (int i = 0; i < 8; i++)
            {
                float x = (i % 4 - 1.5f) * .17f;
                float z = i < 4 ? -.11f : .09f;
                Transform bar = Box(chest,"Gold ingot",new(x,.18f + (i % 3) * .022f,z),
                    new(.142f,.085f,.104f),gold,false);
                bar.localRotation = Quaternion.Euler(0,(i % 3 - 1) * 14,0);
                var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                coin.name = "Gold coin";
                coin.GetComponent<Collider>().enabled = false;
                coin.GetComponent<Renderer>().sharedMaterial = gold;
                Transform piece = coin.transform;
                piece.SetParent(chest,false);
                piece.localPosition = bar.localPosition + new Vector3(.018f,.049f,.008f);
                piece.localScale = new(.085f,.007f,.085f);
            }

            var light = Child(treasure,"Treasure light",new(0,1.08f,-.30f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f,.77f,.44f);
            light.range = 1.7f;
            light.intensity = 2f;
            return treasure;
        }

        void Architecture()
        {
            Box(room, "Vault floor", new(0,-.09f,0), new(3.6f,.18f,3.65f), floor);
            Box(room, "Annex floor", new(0,-.09f,3.15f), new(3.6f,.18f,2.65f), floor);
            Box(room, "Ceiling", new(0,2.89f,1.32f), new(3.6f,.18f,6.3f), wall);
            Box(room, "Rear wall", new(0,1.4f,-1.83f), new(3.6f,2.8f,.15f), wall);
            Box(room, "Annex end wall", new(0,1.4f,4.47f), new(3.6f,2.8f,.15f), wall);

            foreach (int side in new[] { -1, 1 })
            {
                Box(room, "Side wall", new(side * 1.8f,1.4f,1.32f), new(.15f,2.8f,6.3f), wall);
                Box(room, "Base rail", new(side * 1.715f,.09f,1.32f), new(.045f,.18f,6.21f), dark, false);
                Box(room, "Upper conduit", new(side * 1.64f,2.66f,1.32f), new(.13f,.13f,6.21f), dark, false);
                Box(room, "Bulkhead side", new(side * 1.43f,1.4f,1.75f), new(.75f,2.8f,.22f), wall);
            }
            Box(room, "Bulkhead top", new(0,2.53f,1.75f), new(2.12f,.54f,.22f), wall);
            for (int row = 0; row < 16; row++)
            {
                float y = (row + .5f) * .14f;
                float outer = 1.061f;
                float inner = Mathf.Sqrt(Mathf.Max(.0001f, .95f * .95f - (y - 1.07f) * (y - 1.07f)));
                foreach (int side in new[] {-1, 1})
                    Box(room, "Recessed jamb", new(side * (outer + inner) * .5f,y,1.75f),
                        new(outer - inner,.141f,.22f), dark);
            }

            for (int index = 0; index < 5; index++)
            {
                float x = (index - 2) * .20f;
                Box(room, "Lamp socket", new(x,2.42f,1.61f), new(.15f,.115f,.09f), dark, false);
                game.Lamps[index] = Box(room, $"Progress lamp {index + 1}", new(x,2.42f,1.554f),
                    new(.112f,.065f,.025f), game.Off, false).GetComponent<Renderer>();
            }

            CeilingLight(-.85f, 4.2f, new Color(.78f,.90f,1));
            CeilingLight(.95f, 5.2f, new Color(.81f,.91f,1));
            CeilingLight(3.15f, 4.3f, new Color(1,.89f,.73f));
        }

        void CeilingLight(float z, float intensity, Color color)
        {
            Box(room,"Light housing",new(0,2.75f,z),new(.27f,.13f,.8f),dark,false);
            Box(room,"Diffuser",new(0,2.675f,z),new(.18f,.03f,.66f),white,false);
            var lamp = Child(room, "Ceiling light", new(0,2.56f,z)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 4.2f;
            lamp.intensity = intensity;
            lamp.color = color;
        }

        void Door()
        {
            const float centerY = 1.07f;
            Transform collar = Child(room, "Circular frame", new(0,centerY,1.60f));
            Arc(collar,"Faceted collar", .953f, 1.105f, 0, 360, .13f, trim);

            game.Hinge = Child(room,"Vault hinge",new(-1.02f,centerY,1.56f));
            Transform face = Child(game.Hinge,"Circular steel door",new(1.02f,0,0));
            var slab = Arc(face,"Steel slab",0,1.015f,0,360,.17f,steel);
            slab.gameObject.AddComponent<MeshCollider>().sharedMesh = slab.GetComponent<MeshFilter>().sharedMesh;
            Transform accents = Child(face,"Door face",new(0,0,-.098f));
            for (int index = 0; index < 4; index++)
            {
                // Top-left, top-right, bottom-right, bottom-left when viewed from the room.
                float a = 90 - index * 90;
                game.Quadrants[index] = Arc(accents,$"Quadrant {index + 1} status",.39f,.826f,
                    a + 4.5f,a + 85.5f,.044f,game.Red);
            }

            for (int index = 0; index < 8; index++)
            {
                float angle = index * 45;
                Transform spoke = Child(accents,$"Locking tab {index + 1}",Vector3.zero);
                spoke.localRotation = Quaternion.Euler(0,0,angle);
                Box(spoke,"Locking lug",new(.968f,0,-.029f),new(.177f,.119f,.077f),trim,false);
            }

            Box(accents,"Display bezel",new(0,0,-.079f),new(1.12f,.275f,.134f),dark,false);
            Box(accents,"Problem glass",new(0,0,-.148f),new(1.025f,.215f,.019f),screen,false);
            game.Problem = new VaultDisplay(Child(accents,"Problem segments",new(0,0,-.161f)),7,.13f,phosphor,screen);
            Box(room,"Hinge mount",new(-1.09f,centerY,1.48f),new(.15f,.41f,.16f),steel,false);
        }

        void Podium()
        {
            Transform podium = Child(room,"Calculator podium",Vector3.zero);
            Box(podium,"Foot",new(0,.055f,0),new(.54f,.11f,.43f),dark);
            Box(podium,"Stem",new(0,.38f,0),new(.25f,.62f,.24f),steel);
            Box(podium,"Neck",new(0,.73f,0),new(.43f,.13f,.38f),dark);
            Transform deck = Child(podium,"Sloped control deck",new(0,.88f,0));
            deck.localRotation = Quaternion.Euler(53,0,0);
            Box(deck,"Ivory case",Vector3.zero,new(.56f,.63f,.16f),cream);
            Box(deck,"Inset face",new(0,-.04f,-.085f),new(.491f,.478f,.024f),dark,false);
            Box(deck,"Smoked answer screen",new(0,.233f,-.089f),new(.434f,.129f,.032f),screen,false);
            game.Answer = new VaultDisplay(Child(deck,"Answer segments",new(0,.233f,-.112f)),2,.105f,amber,screen,true);

            int[] keypad = { 7, 8, 9, 4, 5, 6, 1, 2, 3, -1, 0, -2 };
            for (int i = 0; i < keypad.Length; i++)
            {
                int key = keypad[i];
                string name = key == -1 ? "Backspace" : key == -2 ? "Submit" : $"Digit {key}";
                var keyTop = Child(deck, name + " travel",
                    new((i % 3 - 1) * .147f,.128f - i / 3 * .108f,-.117f));
                var cap = Box(keyTop,name,Vector3.zero,new(.123f,.085f,.047f),
                    key == -2 ? game.Green : cream);
                game.Buttons[i] = cap.GetComponent<Collider>();
                game.KeyTravel[i] = keyTop;
                Transform mark = Child(keyTop,"Key legend",new(0,0,-.026f));
                if (key >= 0)
                    new VaultDisplay(mark,1,.051f,ink,null).Show(key.ToString());
                else if (key == -1)
                {
                    VaultDisplay.Stroke(mark,new(-.026f,0),new(.028f,0),.006f,ink);
                    VaultDisplay.Stroke(mark,new(-.026f,0),new(-.009f,.014f),.006f,ink);
                    VaultDisplay.Stroke(mark,new(-.026f,0),new(-.009f,-.014f),.006f,ink);
                }
                else
                {
                    VaultDisplay.Stroke(mark,new(-.026f,0),new(-.007f,-.013f),.007f,ink);
                    VaultDisplay.Stroke(mark,new(-.007f,-.013f),new(.026f,.018f),.007f,ink);
                }
            }
        }

        internal static Transform Child(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition = position;
            return t;
        }

        internal static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat,
            bool solid = true)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            if (!solid) piece.GetComponent<Collider>().enabled = false;
            var t = piece.transform;
            t.SetParent(parent,false);
            t.localPosition = position;
            t.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = mat;
            return t;
        }

        static Renderer Arc(Transform parent, string name, float inner, float outer, float start, float end,
            float depth, Material material)
        {
            int divisions = Mathf.CeilToInt((end - start) / 15);
            var vertices = new Vector3[(divisions + 1) * 4];
            var triangles = new System.Collections.Generic.List<int>();
            for (int index = 0; index <= divisions; index++)
            {
                float angle = Mathf.Lerp(start,end,index / (float)divisions) * Mathf.Deg2Rad;
                Vector3 axis = new(Mathf.Cos(angle),Mathf.Sin(angle),0);
                int a = index * 4;
                vertices[a] = axis * inner + Vector3.back * depth / 2;
                vertices[a + 1] = axis * outer + Vector3.back * depth / 2;
                vertices[a + 2] = axis * outer + Vector3.forward * depth / 2;
                vertices[a + 3] = axis * inner + Vector3.forward * depth / 2;
                if (index == divisions) continue;
                for (int edge = 0; edge < 4; edge++)
                {
                    int next = a + (edge + 1) % 4;
                    int current = a + edge;
                    triangles.AddRange(new[] {current,current + 4,next,next,current + 4,next + 4});
                }
            }

            if (end - start < 360)
            {
                int last = divisions * 4;
                triangles.AddRange(new[] {0,1,2,0,2,3,last,last+2,last+1,last,last+3,last+2});
            }
            // Separate the face vertices so each facet keeps its own normal.
            var facets = new Vector3[triangles.Count];
            for (int i = 0; i < facets.Length; i++)
            {
                facets[i] = vertices[triangles[i]];
                triangles[i] = i;
            }
            var mesh = new Mesh { name = name, vertices = facets, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            var piece = Child(parent,name,Vector3.zero).gameObject;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        static Material Paint(string name, int rgb, float metal = 0, float glow = 0)
        {
            Shader shader = GraphicsSettings.currentRenderPipeline
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            var material = new Material(shader) { name = name };
            Color color = new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,255);
            material.color = color;
            material.SetFloat("_Metallic", metal);
            material.SetFloat(material.HasProperty("_Smoothness") ? "_Smoothness" : "_Glossiness", .36f);
            if (glow > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color * glow);
            }
            return material;
        }
    }
}

