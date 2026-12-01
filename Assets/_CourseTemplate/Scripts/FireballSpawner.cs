
using System.Collections.Generic;
using UnityEngine;

public class FireballSpawner : MonoBehaviour
{
    [Header("References")]
    public GameObject fireballPrefab;
    public Transform duckKnight;
    public InputManager inputManager;
    public Collider shieldCollider;

    [Header("Arena Boundaries")]
    public float minX = -4f;
    public float maxX = 4f;
    public float minZ = -4f;
    public float maxZ = 4f;

    [Header("Spawn Position")]
    public float edgeInset = 0.5f;
    public float spawnHeight = 1f;

    [Header("Difficulty")]
    public float roundDuration = 90f;
    public float startingInterval = 7f;
    public float minimumInterval = 2.5f;
    public int maxFireballs = 8;

    [Header("Double Fireball Volleys")]
    public bool enableDoubleVolleys = true;

    [Range(0f, 1f)]
    public float doubleVolleyStartProgress = 0.33f;

    [Range(0f, 1f)]
    public float doubleVolleyChance = 0.5f;

    [Range(0f, 1f)]
    public float guaranteedDoubleProgress = 0.67f;

    [Header("Cleanup")]
    public float fireballLifetime = 8f;

    private float roundStartTime;
    private float nextSpawnTime;
    private bool roundStarted = false;

    private readonly List<GameObject> activeFireballs =
        new List<GameObject>();

    void Update()
    {
        // Wait until gameplay actually begins.
        if (GameManager.instance != null &&
            !GameManager.instance.gameRunning)
            return;

        if (!roundStarted)
        {
            roundStarted = true;
            roundStartTime = Time.time;
            nextSpawnTime = Time.time + startingInterval;
            return;
        }

        // Remove destroyed or inactive fireballs.
        activeFireballs.RemoveAll(
            fireball => fireball == null ||
                        !fireball.activeInHierarchy
        );

        if (Time.time < nextSpawnTime)
            return;

        float elapsed = Time.time - roundStartTime;

        float progress = Mathf.Clamp01(
            elapsed / Mathf.Max(1f, roundDuration)
        );

        float currentInterval = Mathf.Lerp(
            startingInterval,
            minimumInterval,
            progress
        );

        int availableSlots =
            maxFireballs - activeFireballs.Count;

        if (availableSlots > 0)
        {
            bool spawnDouble =
                ShouldSpawnDoubleVolley(progress);

            if (spawnDouble && availableSlots >= 2)
            {
                SpawnDoubleVolley();
            }
            else
            {
                SpawnSingleFireball();
            }
        }

        nextSpawnTime = Time.time +
            Mathf.Max(0.1f, currentInterval);
    }

    bool ShouldSpawnDoubleVolley(float progress)
    {
        if (!enableDoubleVolleys)
            return false;

        if (progress < doubleVolleyStartProgress)
            return false;

        // Final third: always launch two if possible.
        if (progress >= guaranteedDoubleProgress)
            return true;

        return Random.value < doubleVolleyChance;
    }

    void SpawnSingleFireball()
    {
        int edge = Random.Range(0, 4);

        SpawnFireballAt(GetEdgeSpawnPosition(edge));
    }

    void SpawnDoubleVolley()
    {
        // The first fireball comes from a random edge.
        int firstEdge = Random.Range(0, 4);

        // The second comes from a DIFFERENT edge.
        int secondEdge = (
            firstEdge + Random.Range(1, 4)
        ) % 4;

        SpawnFireballAt(
            GetEdgeSpawnPosition(firstEdge)
        );

        SpawnFireballAt(
            GetEdgeSpawnPosition(secondEdge)
        );

        Debug.Log(
            "DUCK KNIGHT: DOUBLE FIREBALL VOLLEY!"
        );
    }

    Vector3 GetEdgeSpawnPosition(int edge)
    {
        float inset = GetSafeInset();

        float left = Mathf.Min(minX, maxX) + inset;
        float right = Mathf.Max(minX, maxX) - inset;
        float bottom = Mathf.Min(minZ, maxZ) + inset;
        float top = Mathf.Max(minZ, maxZ) - inset;

        float x = 0f;
        float z = 0f;

        switch (edge)
        {
            case 0: // North
                x = Random.Range(left, right);
                z = top;
                break;

            case 1: // South
                x = Random.Range(left, right);
                z = bottom;
                break;

            case 2: // West
                x = left;
                z = Random.Range(bottom, top);
                break;

            case 3: // East
                x = right;
                z = Random.Range(bottom, top);
                break;
        }

        return new Vector3(x, spawnHeight, z);
    }

    float GetSafeInset()
    {
        float width = Mathf.Abs(maxX - minX);
        float depth = Mathf.Abs(maxZ - minZ);

        return Mathf.Clamp(
            edgeInset,
            0f,
            Mathf.Min(width, depth) * 0.45f
        );
    }

    void SpawnFireballAt(Vector3 spawnPosition)
    {
        if (fireballPrefab == null)
            return;

        GameObject fireball = Instantiate(
            fireballPrefab,
            spawnPosition,
            Quaternion.identity
        );

        fireball.SetActive(true);

        // Preserve existing fireball and shield behavior.
        DangerZone fireballScript =
            fireball.GetComponent<DangerZone>();

        if (fireballScript != null)
        {
            fireballScript.duckKnight = duckKnight;
            fireballScript.inputManager = inputManager;
            fireballScript.shieldCollider = shieldCollider;

            fireballScript.Initialize(duckKnight);
        }

        activeFireballs.Add(fireball);

        Destroy(fireball, fireballLifetime);
    }

    // Display the spawn perimeter in Scene view.
    void OnDrawGizmosSelected()
    {
        float inset = GetSafeInset();

        float left = Mathf.Min(minX, maxX) + inset;
        float right = Mathf.Max(minX, maxX) - inset;
        float bottom = Mathf.Min(minZ, maxZ) + inset;
        float top = Mathf.Max(minZ, maxZ) - inset;

        Vector3 center = new Vector3(
            (left + right) * 0.5f,
            spawnHeight,
            (bottom + top) * 0.5f
        );

        Vector3 size = new Vector3(
            right - left,
            0f,
            top - bottom
        );

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, size);
    }
}
