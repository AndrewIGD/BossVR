using UnityEditor;
using UnityEngine;
using System.IO;

public class ParticleSystemGenerator
{
    private const string PrefabPath = "Assets/Resources/VFX";

    [MenuItem("Tools/Generate Particle Effects")]
    public static void GenerateAllEffects()
    {
        if (!Directory.Exists(PrefabPath))
        {
            Directory.CreateDirectory(PrefabPath);
            AssetDatabase.Refresh();
        }

        Mesh cubeMesh = GetPrimitiveMesh(PrimitiveType.Cube);
        Material defaultMaterial = new Material(Shader.Find("Particles/Standard Unlit"));
        
        CreateDamageEffect(cubeMesh, defaultMaterial);
        CreateHealingEffect(cubeMesh, defaultMaterial);
        CreateInvisibilityEffect(cubeMesh, defaultMaterial);
        CreateShieldHitEffect(cubeMesh, defaultMaterial);
        CreateBossSmashEffect(cubeMesh, defaultMaterial);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log("Particle Effects Generated successfully in " + PrefabPath);
    }

    private static Mesh GetPrimitiveMesh(PrimitiveType type)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
        GameObject.DestroyImmediate(go);
        return mesh;
    }

    private static void SaveAsPrefab(GameObject go, string name)
    {
        string path = $"{PrefabPath}/{name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        GameObject.DestroyImmediate(go);
    }

    private static void SetupBaseParticleSystem(GameObject go, Mesh mesh, Material mat, out ParticleSystem ps, out ParticleSystemRenderer renderer)
    {
        ps = go.AddComponent<ParticleSystem>();
        renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        renderer.material = mat;
    }

    private static void CreateDamageEffect(Mesh mesh, Material mat)
    {
        GameObject go = new GameObject("DamageEffect");
        SetupBaseParticleSystem(go, mesh, mat, out var ps, out var renderer);

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        main.startColor = Color.red;
        main.playOnAwake = true;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0.0f, 5, 10) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        SaveAsPrefab(go, "DamageEffect");
    }

    private static void CreateHealingEffect(Mesh mesh, Material mat)
    {
        GameObject go = new GameObject("HealingEffect");
        SetupBaseParticleSystem(go, mesh, mat, out var ps, out var renderer);

        var main = ps.main;
        main.duration = 2f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        Color transparentGreen = Color.green;
        transparentGreen.a = 0.6f;
        main.startColor = transparentGreen;
        main.gravityModifier = -0.1f;

        var emission = ps.emission;
        emission.rateOverTime = 15f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.5f;
        shape.arc = 360f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        SaveAsPrefab(go, "HealingEffect");
    }

    private static void CreateInvisibilityEffect(Mesh mesh, Material mat)
    {
        GameObject go = new GameObject("InvisibilityEffect");
        SetupBaseParticleSystem(go, mesh, mat, out var ps, out var renderer);

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        main.startColor = Color.white;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0.0f, 30, 40) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = gradient;

        SaveAsPrefab(go, "InvisibilityEffect");
    }

    private static void CreateShieldHitEffect(Mesh mesh, Material mat)
    {
        GameObject go = new GameObject("ShieldHitEffect");
        SetupBaseParticleSystem(go, mesh, mat, out var ps, out var renderer);

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        main.startColor = Color.yellow;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0.0f, 15, 20) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.3f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        SaveAsPrefab(go, "ShieldHitEffect");
    }

    private static void CreateBossSmashEffect(Mesh mesh, Material mat)
    {
        GameObject go = new GameObject("BossSmashEffect");
        SetupBaseParticleSystem(go, mesh, mat, out var ps, out var renderer);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        main.startColor = Color.gray;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0.0f, 100, 150) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;
        shape.arc = 360f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.gray, 0f), new GradientColorKey(Color.black, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = gradient;

        SaveAsPrefab(go, "BossSmashEffect");
    }
}
