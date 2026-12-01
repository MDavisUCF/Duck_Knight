
using System.Collections.Generic;
using UnityEngine;

public class GoblinSpawner : MonoBehaviour
{
    [Header("References")]
    public GameObject[] goblinPrefabs;
    public Transform duckKnight;
    public InputManager inputManager;
    public Collider swordCollider;

    [Header("Arena Boundaries")]
    public float minX = -4f;
    public float maxX = 4f;
    public float minZ = -4f;
    public float maxZ = 4f;

    [Header("Spawn Position")]
    public float edgeInset = 0.5f;
    public float spawnHeight = 0.5f;

    [Header("Ground Detection")]
    public bool snapToGround = true;
    public LayerMask groundLayer = ~0;
    public float groundRayStartHeight = 30f;

    [Header("Difficulty")]
    public float roundDuration = 60f;
    public float startingInterval = 5f;
    public float minimumInterval = 1.5f;
    public int maxGoblins = 8;

    private float roundStartTime;
    private float nextSpawnTime;
    private bool roundStarted = false;

    private readonly List<GameObject> spawnedGoblins =
        new List<GameObject>();

    void Update()
    {
        // Do not spawn until gameplay begins.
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

        // Remove destroyed or inactive goblins.
        spawnedGoblins.RemoveAll(
            goblin => goblin == null ||
                      !goblin.activeInHierarchy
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

        // Respect the maximum active goblin count.
        if (spawnedGoblins.Count < maxGoblins)
        {
            SpawnGoblin();
        }

        nextSpawnTime = Time.time +
            Mathf.Max(0.1f, currentInterval);
    }

    void SpawnGoblin()
    {
        if (goblinPrefabs == null ||
            goblinPrefabs.Length == 0)
            return;

        GameObject selectedPrefab = goblinPrefabs[
            Random.Range(0, goblinPrefabs.Length)
        ];

        if (selectedPrefab == null)
            return;

        Vector3 spawnPosition = GetEdgeSpawnPosition();

        GameObject goblin = Instantiate(
            selectedPrefab,
            spawnPosition,
            Quaternion.identity
        );

        goblin.SetActive(true);

        // Preserve existing chase behavior.
        GoblinChase chase =
            goblin.GetComponent<GoblinChase>();

        if (chase != null)
            chase.duckKnight = duckKnight;

        // Preserve sword hit detection.
        ScoreZone scoreZone =
            goblin.GetComponent<ScoreZone>();

        if (scoreZone != null)
        {
            scoreZone.inputManager = inputManager;
            scoreZone.swordCollider = swordCollider;
        }

        spawnedGoblins.Add(goblin);

        Debug.Log(
            "DUCK KNIGHT: Spawning " +
            selectedPrefab.name +
            " at " + spawnPosition
        );
    }

    Vector3 GetEdgeSpawnPosition()
    {
        float inset = GetSafeInset();

        float left = Mathf.Min(minX, maxX) + inset;
        float right = Mathf.Max(minX, maxX) - inset;
        float bottom = Mathf.Min(minZ, maxZ) + inset;
        float top = Mathf.Max(minZ, maxZ) - inset;

        float x = 0f;
        float z = 0f;

        // Pick one of the four arena edges.
        int edge = Random.Range(0, 4);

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

        Vector3 position = new Vector3(
            x, spawnHeight, z
        );

        // Find the ground at the selected position.
        if (snapToGround)
        {
            Vector3 rayOrigin = new Vector3(
                x, groundRayStartHeight, z
            );

            if (Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit hit,
                100f,
                groundLayer,
                QueryTriggerInteraction.Ignore
            ))
            {
                position.y = hit.point.y + spawnHeight;
            }
        }

        return position;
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

    // Show the spawn perimeter in the Scene view.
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
