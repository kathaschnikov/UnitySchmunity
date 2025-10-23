using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class OrganicPlantingSystem : MonoBehaviour
{
    [Header("Structure Prefabs")]
    [SerializeField] private GameObject[] structurePrefabs;      // multiple options
    [SerializeField] private LayerMask placeableLayers;          // ground + structures

    [Header("Planting Settings")]
    [SerializeField] private float placementDistance = 100f;
    [SerializeField] private float spawnSpacing = 0.5f;

    [Header("Vertical / Height Settings")]
    [SerializeField] private float maxVerticalBuildHeight = 10f;
    [SerializeField] private float verticalStep = 0.5f;
    [SerializeField] private float heightNoise = 0.25f;

    [Header("Variation Settings")]
    [SerializeField] private float sizeVariation = 0.5f;
    [SerializeField] private float growthVariation = 0.5f;

    [Header("Fusion Settings")]
    [SerializeField] private float mergeDistance = 0.6f;         // how close structures must be to blend
    [SerializeField] private float mergeSpeed = 0.5f;            // how fast they move together

    private bool isPlanting = false;
    private Vector3 lastSpawnPosition;
    private float currentHeight = 0f;
    private List<Transform> spawnedStructures = new List<Transform>();

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            isPlanting = true;
            lastSpawnPosition = Vector3.zero;
            currentHeight = 0f;
        }

        if (Input.GetMouseButtonUp(0))
        {
            isPlanting = false;
        }

        if (isPlanting)
        {
            TrySpawnAlongMouse();
        }
    }

    void TrySpawnAlongMouse()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, placementDistance, placeableLayers))
        {
            Vector3 basePos = hit.point;
            Vector3 spawnPos = basePos;

            // move upward as player keeps painting
            currentHeight += verticalStep * Time.deltaTime;
            currentHeight = Mathf.Min(currentHeight, maxVerticalBuildHeight);

            spawnPos.y += currentHeight + Random.Range(-heightNoise, heightNoise);

            if (lastSpawnPosition == Vector3.zero || Vector3.Distance(spawnPos, lastSpawnPosition) >= spawnSpacing)
            {
                SpawnStructure(spawnPos, hit.normal);
                lastSpawnPosition = spawnPos;
            }
        }
    }

    void SpawnStructure(Vector3 position, Vector3 normal)
    {
        // pick random prefab
        GameObject prefab = structurePrefabs[Random.Range(0, structurePrefabs.Length)];
        position += normal * 0.02f;

        GameObject newStructure = Instantiate(prefab, position, Quaternion.identity);
        spawnedStructures.Add(newStructure.transform);

        // variation
        float randomScaleMult = 1f + Random.Range(-sizeVariation, sizeVariation);
        float randomGrowthMult = 1f + Random.Range(-growthVariation, growthVariation);

        // growth setup
        ProceduralStructure ps = newStructure.GetComponent<ProceduralStructure>();
        if (ps != null)
        {
            ps.SetGrowthVariation(randomGrowthMult, randomScaleMult);
            ps.StartGrowing();
        }

        // start organic blending coroutine
        StartCoroutine(BlendWithNearbyStructures(newStructure.transform));
    }

    IEnumerator BlendWithNearbyStructures(Transform obj)
    {
        while (obj != null)
        {
            foreach (Transform other in spawnedStructures)
            {
                if (other == null || other == obj) continue;

                float dist = Vector3.Distance(obj.position, other.position);
                if (dist < mergeDistance)
                {
                    // move toward midpoint
                    Vector3 midpoint = (obj.position + other.position) / 2f;
                    obj.position = Vector3.Lerp(obj.position, midpoint, Time.deltaTime * mergeSpeed);
                    other.position = Vector3.Lerp(other.position, midpoint, Time.deltaTime * mergeSpeed);

                    // subtle scale increase for blending feel
                    obj.localScale = Vector3.Lerp(obj.localScale, obj.localScale * 1.02f, Time.deltaTime * 0.3f);
                }
            }
            yield return null;
        }
    }
}
