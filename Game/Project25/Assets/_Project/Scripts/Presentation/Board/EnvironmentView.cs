using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.Board
{
    /// <summary>
    /// The world around the board: the floating island it rests on, rocks and trees along its edge,
    /// drifting clouds below and a sky gradient behind. Decoration only; nothing here overlaps the
    /// route, the pawns or the homes, and nothing can be tapped.
    /// </summary>
    public sealed class EnvironmentView : MonoBehaviour
    {
        private struct Drifter
        {
            public Transform Transform;
            public float Speed;
            public float BobPhase;
            public float BaseY;
        }

        private readonly List<Drifter> _clouds = new List<Drifter>();
        private Camera _camera;
        private Transform _sky;
        private float _minX, _maxX;

        public void Build(ClassicKit kit, BoardTheme theme, Camera camera, Vector3 centre, float slabWidth, float slabDepth)
        {
            _camera = camera;
            if (kit.Has(ClassicKit.IslandTop))
            {
                kit.Spawn(ClassicKit.IslandTop, transform, theme.IslandTop, 0.15f).transform.position = new Vector3(centre.x, 0f, centre.z);
            }
            if (kit.Has(ClassicKit.IslandRock))
            {
                kit.Spawn(ClassicKit.IslandRock, transform, theme.IslandRock, 0.1f).transform.position = new Vector3(centre.x, 0f, centre.z);
            }

            float ground = -0.55f;
            float halfW = slabWidth * 0.5f, halfD = slabDepth * 0.5f;
            var random = new System.Random(25);

            // Along the left, right and far edges. The near edge only gets low rocks so nothing leans over the homes.
            if (kit.Has(ClassicKit.Rock) && kit.Has(ClassicKit.TreeTop))
            {
                for (float z = centre.z - halfD + 0.6f; z < centre.z + halfD; z += 1.45f)
                {
                    Decorate(kit, theme, random, new Vector3(centre.x - halfW - 0.62f, ground, z), true);
                    Decorate(kit, theme, random, new Vector3(centre.x + halfW + 0.62f, ground, z), true);
                }
                for (float x = centre.x - halfW + 0.4f; x < centre.x + halfW; x += 1.3f)
                {
                    Decorate(kit, theme, random, new Vector3(x, ground, centre.z + halfD + 0.6f), true);
                    Decorate(kit, theme, random, new Vector3(x, ground, centre.z - halfD - 0.6f), false);
                }
            }

            if (kit.Has(ClassicKit.Cloud))
            {
                _minX = centre.x - 16f;
                _maxX = centre.x + 16f;
                for (int i = 0; i < 9; i++)
                {
                    var cloud = kit.Spawn(ClassicKit.Cloud, transform, theme.Cloud, 0f);
                    float scale = 0.8f + (float)random.NextDouble() * 1.1f;
                    cloud.transform.localScale = Vector3.one * scale;
                    float y = -3.5f - (float)random.NextDouble() * 3.5f;
                    cloud.transform.position = new Vector3(
                        Mathf.Lerp(_minX, _maxX, (float)random.NextDouble()), y,
                        centre.z - halfD - 4f + (float)random.NextDouble() * (slabDepth + 8f));
                    _clouds.Add(new Drifter
                    {
                        Transform = cloud.transform,
                        Speed = 0.12f + (float)random.NextDouble() * 0.22f,
                        BobPhase = (float)random.NextDouble() * 6.28f,
                        BaseY = y,
                    });
                }
            }

            BuildSky(theme);
        }

        private void Decorate(ClassicKit kit, BoardTheme theme, System.Random random, Vector3 position, bool allowTrees)
        {
            float roll = (float)random.NextDouble();
            if (roll < 0.22f) return; // leave gaps so the edge does not look like a fence

            position += new Vector3(((float)random.NextDouble() - 0.5f) * 0.3f, 0f, ((float)random.NextDouble() - 0.5f) * 0.5f);
            float turn = (float)random.NextDouble() * 360f;

            if (allowTrees && roll > 0.62f)
            {
                float scale = 0.7f + (float)random.NextDouble() * 0.45f;
                var trunk = kit.Spawn(ClassicKit.TreeTrunk, transform, theme.TreeTrunk, 0.1f);
                trunk.transform.position = position;
                trunk.transform.localScale = Vector3.one * scale;
                var crown = kit.Spawn(ClassicKit.TreeTop, trunk.transform, theme.TreeTop * (0.85f + (float)random.NextDouble() * 0.3f), 0.1f);
                crown.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            }
            else
            {
                var rock = kit.Spawn(ClassicKit.Rock, transform, theme.Rock * (0.8f + (float)random.NextDouble() * 0.35f), 0.1f);
                rock.transform.position = position;
                rock.transform.rotation = Quaternion.Euler(0f, turn, 0f);
                rock.transform.localScale = Vector3.one * (0.3f + (float)random.NextDouble() * 0.45f);
            }
        }

        private void BuildSky(BoardTheme theme)
        {
            var template = Resources.Load<Material>(ClassicKit.SkyMaterialPath);
            if (template == null || _camera == null) return; // the camera's flat background colour remains

            // A tall strip texture, dark above and lighter towards the horizon.
            const int height = 64;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                texture.SetPixel(0, y, Color.Lerp(theme.SkyBottom, theme.SkyTop, Mathf.SmoothStep(0f, 1f, t)));
            }
            texture.Apply();

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Sky";
            Destroy(quad.GetComponent<Collider>());
            var renderer = quad.GetComponent<MeshRenderer>();
            var material = new Material(template);
            material.mainTexture = texture;
            material.color = Color.white;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _sky = quad.transform;
            _sky.SetParent(_camera.transform, false);
            _sky.localPosition = new Vector3(0f, 0f, _camera.farClipPlane - 2f);
            _sky.localRotation = Quaternion.identity;
        }

        private void LateUpdate()
        {
            if (_sky != null && _camera != null)
            {
                float size = _camera.orthographicSize;
                _sky.localPosition = new Vector3(0f, 0f, _camera.farClipPlane - 2f);
                _sky.localScale = new Vector3(size * 2f * Mathf.Max(0.1f, _camera.aspect) + 1f, size * 2f + 1f, 1f);
            }

            for (int i = 0; i < _clouds.Count; i++)
            {
                var cloud = _clouds[i];
                var p = cloud.Transform.position;
                p.x += cloud.Speed * Time.deltaTime;
                if (p.x > _maxX) p.x = _minX;
                p.y = cloud.BaseY + Mathf.Sin(Time.time * 0.4f + cloud.BobPhase) * 0.15f;
                cloud.Transform.position = p;
            }
        }
    }
}
