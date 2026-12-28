using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Presentation.Board
{
    /// <summary>
    /// The board's kit of parts (tile, pawn, die, pad, gate...) modelled in Blender and exported to
    /// Resources/Classic/ClassicKit.fbx by Art/Blender/scripts/build_classic_kit.py.
    /// Parts are single meshes with their origin at the bottom centre; layout and colour are applied here,
    /// so new routes and themes never need new models. If the kit is missing, simple primitives are used
    /// instead so the game always runs.
    /// </summary>
    public sealed class ClassicKit
    {
        public const string ResourcePath = "Classic/ClassicKit";

        /// <summary>A real material asset, so its shader ships in device builds (see KitMaterialAsset in the editor code).</summary>
        public const string MaterialPath = "Classic/KitMaterial";

        // Part names, as the objects are named in Blender.
        public const string Tile = "Tile";
        public const string TileRing = "TileRing";
        public const string Pawn = "Pawn";
        public const string DieBody = "DieBody";
        public const string DiePips = "DiePips";
        public const string HomePad = "HomePad";
        public const string Gate = "Gate";
        public const string PathSegment = "PathSegment";
        public const string Slab = "Slab";
        public const string SlabRim = "SlabRim";
        public const string EmblemPrefix = "Emblem";
        public const string IslandTop = "IslandTop";
        public const string IslandRock = "IslandRock";
        public const string Rock = "Rock";
        public const string TreeTop = "TreeTop";
        public const string TreeTrunk = "TreeTrunk";
        public const string Cloud = "Cloud";

        /// <summary>An unlit material asset for the sky backdrop (created by the editor alongside the kit material).</summary>
        public const string SkyMaterialPath = "Classic/SkyMaterial";

        // Sizes the parts are modelled at, in board units. Views use these for stacking and placement.
        public const float TileHeight = 0.14f;
        public const float PawnHeight = 0.43f;
        public const float PadHeight = 0.08f;
        public const float DieSize = 0.42f;
        public const float SlabWidth = 7.3f;
        public const float SlabDepth = 15.4f;

        private struct Part
        {
            public Mesh Mesh;
            public Quaternion Rotation;
            public Vector3 Scale;
        }

        private readonly Dictionary<string, Part> _parts = new Dictionary<string, Part>();
        private readonly Material _template;

        public bool HasModels { get { return _parts.Count > 0; } }

        private ClassicKit()
        {
            _template = Resources.Load<Material>(MaterialPath);
            if (_template == null)
            {
                // Editor-only safety net; on a device this would be missing, hence the asset above.
                var pipeline = GraphicsSettings.currentRenderPipeline;
                _template = pipeline != null ? pipeline.defaultMaterial : null;
                Debug.LogWarning("[Kit] " + MaterialPath + " is missing from Resources; device builds will render without materials.");
            }
        }

        public static ClassicKit Load()
        {
            var kit = new ClassicKit();
            var model = Resources.Load<GameObject>(ResourcePath);
            if (model == null) return kit;

            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var t = filter.transform;
                // Blender appends ".001" to a name that is already taken; tolerate that.
                string partName = filter.gameObject.name;
                int dot = partName.IndexOf('.');
                if (dot > 0) partName = partName.Substring(0, dot);
                kit._parts[partName] = new Part
                {
                    Mesh = filter.sharedMesh,
                    // Keep whatever orientation and unit scale the importer gave the part.
                    Rotation = Quaternion.Inverse(model.transform.rotation) * t.rotation,
                    Scale = t.lossyScale,
                };
            }
            return kit;
        }

        public bool Has(string part)
        {
            return _parts.ContainsKey(part);
        }

        /// <summary>
        /// Creates a part under <paramref name="parent"/>. The returned object has an identity transform with its
        /// origin at the part's bottom centre; move and scale that, not the mesh child.
        /// </summary>
        /// <summary>Shows a mesh made in code with the kit's material, so it is lit and built like every kit part.</summary>
        public GameObject SpawnMesh(string name, Mesh mesh, Transform parent, Color color, float smoothness = 0.2f)
        {
            var visual = new GameObject(name);
            visual.transform.SetParent(parent, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (_template != null) renderer.sharedMaterial = _template;
            else ApplyTemplate(visual);
            Paint(visual, color, smoothness);
            return visual;
        }

        public GameObject Spawn(string part, Transform parent, Color color, float smoothness = 0.45f)
        {
            var holder = new GameObject(part);
            holder.transform.SetParent(parent, false);

            GameObject visual;
            Part found;
            if (_parts.TryGetValue(part, out found))
            {
                visual = new GameObject("Mesh");
                visual.transform.SetParent(holder.transform, false);
                visual.transform.localRotation = found.Rotation;
                visual.transform.localScale = found.Scale;
                visual.AddComponent<MeshFilter>().sharedMesh = found.Mesh;
                var renderer = visual.AddComponent<MeshRenderer>();
                if (_template != null) renderer.sharedMaterial = _template;
            }
            else
            {
                visual = Fallback(part, holder.transform);
                ApplyTemplate(visual);
            }

            Paint(visual, color, smoothness);
            return holder;
        }

        /// <summary>The mesh child of a spawned part.</summary>
        public static Transform Visual(GameObject spawned)
        {
            return spawned.transform.GetChild(0);
        }

        public static void Paint(GameObject visual, Color color, float smoothness = 0.45f)
        {
            color.a = 1f;
            var renderer = visual.GetComponent<Renderer>();
            if (renderer == null) return;
            var material = renderer.material;
            material.color = color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        }

        /// <summary>Adds a box collider that encloses the part, on the holder, so taps can find it.</summary>
        public static BoxCollider AddCollider(GameObject spawned)
        {
            var renderer = spawned.GetComponentInChildren<Renderer>();
            var box = spawned.AddComponent<BoxCollider>();
            if (renderer != null)
            {
                var bounds = renderer.bounds;
                box.center = spawned.transform.InverseTransformPoint(bounds.center);
                var size = spawned.transform.InverseTransformVector(bounds.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            }
            return box;
        }

        // Stand-ins with the same footprint and a bottom-centre origin, used when the FBX is not present.
        private static GameObject Fallback(string part, Transform holder)
        {
            PrimitiveType type = PrimitiveType.Cube;
            Vector3 size = new Vector3(0.5f, 0.2f, 0.5f);
            switch (part)
            {
                case Tile: type = PrimitiveType.Cylinder; size = new Vector3(0.84f, TileHeight, 0.84f); break;
                case TileRing: type = PrimitiveType.Cylinder; size = new Vector3(0.98f, 0.05f, 0.98f); break;
                case Pawn: type = PrimitiveType.Cylinder; size = new Vector3(0.5f, PawnHeight, 0.5f); break;
                case DieBody: size = Vector3.one * DieSize; break;
                case DiePips: size = Vector3.one * 0.001f; break;
                case HomePad: size = new Vector3(1.35f, PadHeight, 1.35f); break;
                case Gate: size = new Vector3(2.8f, 1.0f, 0.3f); break;
                case PathSegment: size = new Vector3(0.09f, 0.04f, 1f); break;
                case Slab: size = new Vector3(7.3f, 0.4f, 15.4f); break;
                case SlabRim: size = new Vector3(7.5f, 0.18f, 15.6f); break;
                default: size = new Vector3(0.12f, 0.02f, 0.12f); break;
            }

            var visual = GameObject.CreatePrimitive(type);
            Object.Destroy(visual.GetComponent<Collider>());
            visual.name = "Mesh";
            visual.transform.SetParent(holder, false);
            // Unity's cylinder is two units tall; everything else is one.
            float yScale = type == PrimitiveType.Cylinder ? size.y * 0.5f : size.y;
            visual.transform.localScale = new Vector3(size.x, yScale, size.z);
            float bottom = part == DieBody || part == DiePips ? 0f : size.y * 0.5f;
            if (part == Slab) bottom = -size.y * 0.5f;
            if (part == SlabRim) bottom = -0.4f - size.y * 0.5f + 0.03f;
            visual.transform.localPosition = new Vector3(0f, bottom, 0f);
            return visual;
        }

        private void ApplyTemplate(GameObject visual)
        {
            var renderer = visual.GetComponent<Renderer>();
            if (renderer != null && _template != null) renderer.sharedMaterial = _template;
        }
    }
}
