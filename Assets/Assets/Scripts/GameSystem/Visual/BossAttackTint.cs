using UnityEngine;

public sealed class BossAttackTint : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int MaterialColor = Shader.PropertyToID("_Color");
    [SerializeField] private Color shadow = new Color(0.012f, 0.028f, 0.09f);
    [SerializeField] private Color highlight = new Color(0.19f, 0.39f, 0.95f);

    private void Awake() => Apply(shadow, highlight);

    internal void Apply(Color shadow, Color highlight) => Apply(gameObject, shadow, highlight);

    internal static void Apply(GameObject root, Color shadow, Color highlight)
    {
        var properties = new MaterialPropertyBlock();
        foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = system.main;
            main.startColor = Recolor(main.startColor, shadow, highlight);
            var lifetime = system.colorOverLifetime;
            if (lifetime.enabled) lifetime.color = Recolor(lifetime.color, shadow, highlight);
            var speed = system.colorBySpeed;
            if (speed.enabled) speed.color = Recolor(speed.color, shadow, highlight);
            ResetMaterialTint(system.GetComponent<ParticleSystemRenderer>(), properties);
        }
        foreach (var trail in root.GetComponentsInChildren<TrailRenderer>(true))
        {
            trail.colorGradient = Recolor(trail.colorGradient, shadow, highlight);
            ResetMaterialTint(trail, properties);
        }
    }

    private static void ResetMaterialTint(Renderer renderer, MaterialPropertyBlock properties)
    {
        if (renderer == null) return;
        renderer.GetPropertyBlock(properties);
        properties.SetColor(BaseColor, Color.white);
        properties.SetColor(MaterialColor, Color.white);
        renderer.SetPropertyBlock(properties);
    }

    private static Color Recolor(Color color, Color shadow, Color highlight)
    {
        float brightness = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
        Color result = Color.Lerp(shadow, highlight, brightness);
        result.a = color.a;
        return result;
    }

    private static Gradient Recolor(Gradient gradient, Color shadow, Color highlight)
    {
        var keys = gradient.colorKeys;
        for (int i = 0; i < keys.Length; i++)
            keys[i].color = Recolor(keys[i].color, shadow, highlight);
        var result = new Gradient { mode = gradient.mode };
        result.SetKeys(keys, gradient.alphaKeys);
        return result;
    }

    private static ParticleSystem.MinMaxGradient Recolor(ParticleSystem.MinMaxGradient source, Color shadow, Color highlight)
    {
        switch (source.mode)
        {
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(Recolor(source.colorMin, shadow, highlight),
                    Recolor(source.colorMax, shadow, highlight));
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(Recolor(source.gradientMin, shadow, highlight),
                    Recolor(source.gradientMax, shadow, highlight));
            case ParticleSystemGradientMode.Gradient:
            case ParticleSystemGradientMode.RandomColor:
                return new ParticleSystem.MinMaxGradient(Recolor(source.gradient, shadow, highlight)) { mode = source.mode };
            default:
                return new ParticleSystem.MinMaxGradient(Recolor(source.color, shadow, highlight));
        }
    }
}
