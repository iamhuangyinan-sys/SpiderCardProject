using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BeginPanelAmbientGlow : MaskableGraphic
{
    [SerializeField] private ParticleSystem emitter;
    [SerializeField] private ParticleSystem leftEdgeGlow;
    [SerializeField] private ParticleSystem rightEdgeGlow;

    private static readonly Vector2[] Star = MakeOutline(8, true);
    private static readonly Vector2[] Circle = MakeOutline(32, false);
    private static readonly GlowRing[] StarRings = { new GlowRing(0.7f, 1f), new GlowRing(1f, 0f) };
    private static readonly GlowRing[] HaloRings = { new GlowRing(0.42f, 0.48f), new GlowRing(1f, 0f) };
    private static readonly GlowRing[] FogRings =
    {
        new GlowRing(0.24f, 0.93f), new GlowRing(0.49f, 0.64f), new GlowRing(0.72f, 0.30f),
        new GlowRing(0.90f, 0.08f), new GlowRing(1f, 0f)
    };

    private readonly struct GlowRing
    {
        public readonly float radius;
        public readonly float opacity;

        public GlowRing(float radius, float opacity)
        {
            this.radius = radius;
            this.opacity = opacity;
        }
    }

    private ParticleSystem.Particle[] particles = System.Array.Empty<ParticleSystem.Particle>();

    private void LateUpdate() => SetVerticesDirty();

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        DrawEmitter(mesh, leftEdgeGlow, false);
        DrawEmitter(mesh, rightEdgeGlow, false);
        DrawEmitter(mesh, emitter, true);
    }

    private void DrawEmitter(VertexHelper mesh, ParticleSystem source, bool stars)
    {
        if (source == null) return;

        int count = source.particleCount;
        if (count == 0) return;
        if (particles.Length < count) particles = new ParticleSystem.Particle[source.main.maxParticles];
        count = source.GetParticles(particles);

        // Native Particle Systems simulate the particles. This graphic draws them on the Overlay Canvas.
        Matrix4x4 emitterToCanvas = rectTransform.worldToLocalMatrix * source.transform.localToWorldMatrix;
        for (int i = 0; i < count; i++)
        {
            ParticleSystem.Particle particle = particles[i];
            Color tint = (Color)particle.GetCurrentColor(source) * color;
            if (tint.a <= 0f) continue;

            Vector2 center = emitterToCanvas.MultiplyPoint3x4(particle.position);
            if (stars)
            {
                float radius = particle.GetCurrentSize(source) * 0.5f;
                Color halo = tint;
                halo.a *= 0.32f;
                DrawShape(mesh, center, Vector2.one * (radius * 1.65f), halo, Circle, HaloRings);
                DrawShape(mesh, center, Vector2.one * (radius * 1.12f), tint, Star, StarRings);
            }
            else
            {
                Vector2 radii = particle.GetCurrentSize3D(source) * 0.5f;
                DrawShape(mesh, center, radii, tint, Circle, FogRings);
            }
        }
    }

    private static void DrawShape(VertexHelper mesh, Vector2 center, Vector2 radii, Color tint,
        Vector2[] outline, GlowRing[] rings)
    {
        int centerIndex = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);

        int segments = outline.Length;
        for (int ringIndex = 0; ringIndex < rings.Length; ringIndex++)
        {
            GlowRing ring = rings[ringIndex];
            Color ringColor = tint;
            ringColor.a *= ring.opacity;
            int start = mesh.currentVertCount;
            for (int i = 0; i < segments; i++)
                mesh.AddVert(center + Vector2.Scale(outline[i], radii) * ring.radius, ringColor, Vector2.zero);

            for (int i = 0; i < segments; i++)
            {
                int vertex = start + i;
                int next = start + ((i + 1) % segments);
                if (ringIndex == 0)
                {
                    mesh.AddTriangle(centerIndex, next, vertex);
                    continue;
                }

                mesh.AddTriangle(vertex - segments, next - segments, vertex);
                mesh.AddTriangle(vertex, next - segments, next);
            }
        }
    }

    private static Vector2[] MakeOutline(int segments, bool star)
    {
        var outline = new Vector2[segments];
        for (int i = 0; i < outline.Length; i++)
        {
            float angle = Mathf.PI * 2f * i / segments;
            float length = star && i % 2 != 0 ? 0.28f : 1f;
            float width = star ? 0.8f : 1f;
            outline[i] = new Vector2(Mathf.Cos(angle) * width, Mathf.Sin(angle)) * length;
        }
        return outline;
    }
}
