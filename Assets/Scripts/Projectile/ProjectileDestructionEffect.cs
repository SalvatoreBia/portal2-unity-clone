using UnityEngine;
using System.Collections;

/// <summary>
/// Manages the visual destruction effect for the portal projectile.
/// procedurally generates a particle system to simulate shattering debris.
/// </summary>
public class ProjectileDestructionEffect : MonoBehaviour
{
    private const float PARTICLE_DURATION = 1.0f;
    private const float PARTICLE_LIFETIME_MIN_FACTOR = 0.5f;
    private const float PARTICLE_SPEED_MIN = 2.0f;
    private const float PARTICLE_SPEED_MAX = 5.0f;
    private const float PARTICLE_SIZE_MIN = 0.1f;
    private const float PARTICLE_SIZE_MAX = 0.25f;
    private const float PARTICLE_GRAVITY = 1.0f;
    private const int BURST_COUNT_MIN = 10;
    private const int BURST_COUNT_MAX = 20;
    private const float CONE_ANGLE = 45f;
    private const float CONE_RADIUS = 0.1f;
    private const float COLLISION_DAMPEN = 0.5f;
    private const float COLLISION_BOUNCE = 0.5f;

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
        main.duration = PARTICLE_DURATION;
        main.startLifetime = new ParticleSystem.MinMaxCurve(LifeTime * PARTICLE_LIFETIME_MIN_FACTOR, LifeTime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(PARTICLE_SPEED_MIN, PARTICLE_SPEED_MAX);
        main.startSize = new ParticleSystem.MinMaxCurve(PARTICLE_SIZE_MIN, PARTICLE_SIZE_MAX);
        main.gravityModifier = PARTICLE_GRAVITY;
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
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, BURST_COUNT_MIN, BURST_COUNT_MAX) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = CONE_ANGLE;
        shape.radius = CONE_RADIUS;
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
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.dampen = COLLISION_DAMPEN;
        collision.bounce = COLLISION_BOUNCE;

        ps.Play();
        
        Destroy(gameObject, main.duration + main.startLifetime.constantMax);
    }
}
