using UnityEngine;
using System.Collections;

/// <summary>
/// Manages the visual destruction effect for the portal projectile.
/// procedurally generates a particle system to simulate shattering debris.
/// </summary>
public class ProjectileDestructionEffect : MonoBehaviour
{
    public float LifeTime = 1.0f;
    public float ShrinkDuration = 0.5f;

    /// <summary>
    /// Initializes and plays the destruction effect.
    /// </summary>
    /// <param name="normal">The surface normal where the projectile hit.</param>
    /// <param name="portalMaterial">The material of the portal (to match color).</param>
    public void Initialize(Vector3 normal, Material portalMaterial)
    {
        ParticleSystem ps = gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer psr = gameObject.GetComponent<ParticleSystemRenderer>();

        var main = ps.main;
        main.loop = false;
        main.duration = 1.0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(LifeTime * 0.5f, LifeTime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 5.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        main.gravityModifier = 1.0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        
        if (portalMaterial != null)
        {
             if (portalMaterial.HasProperty("_Color"))
                main.startColor = portalMaterial.color;
             else if (portalMaterial.HasProperty("_TintColor"))
                 main.startColor = portalMaterial.GetColor("_TintColor");
        }

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 10, 20) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 45f;
        shape.radius = 0.1f;
        shape.rotation = Quaternion.LookRotation(normal).eulerAngles;

        psr.renderMode = ParticleSystemRenderMode.Mesh;
        GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
        psr.mesh = cubeMesh;
        
        if (portalMaterial != null)
        {
            psr.material = portalMaterial;
        }
        
        Destroy(tempCube); 

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0.0f, 1.0f);
        curve.AddKey(1.0f, 0.0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1.0f, curve);

        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.dampen = 0.5f;
        collision.bounce = 0.5f;

        ps.Play();
        
        Destroy(gameObject, main.duration + main.startLifetime.constantMax);
    }
}
