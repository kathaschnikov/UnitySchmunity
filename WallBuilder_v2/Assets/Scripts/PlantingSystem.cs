using UnityEngine;

public class PlantingSystem : MonoBehaviour
{
    [Header("Planting Settings")]
    [SerializeField] private GameObject structurePrefab;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float placementDistance = 100f;
    [SerializeField] private float spawnSpacing = 0.5f;

    [Header("Vertical / Height Settings")]
    [SerializeField] private float maxVerticalBuildHeight = 10f;   // how high structures can go
    [SerializeField] private float verticalStep = 0.5f;            // how much higher next block can be
    [SerializeField] private float heightNoise = 0.25f;            // adds natural variation

    [Header("Variation")]
    [SerializeField] private float sizeVariation = 0.5f;           // +/- random scale per block
    [SerializeField] private float growthVariation = 0.5f;         // +/- random growth speed

    private bool isPlanting = false;
    private Vector3 lastSpawnPosition;
    private float currentHeight = 0f;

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

        if (Physics.Raycast(ray, out RaycastHit hit, placementDistance, groundLayer))
        {
            Vector3 basePos = hit.point;
            Vector3 spawnPos = basePos;

            // Move upward over time as you paint
            currentHeight += verticalStep * Time.deltaTime;
            currentHeight = Mathf.Min(currentHeight, maxVerticalBuildHeight);

            spawnPos.y += currentHeight + Random.Range(-heightNoise, heightNoise);

            if (lastSpawnPosition == Vector3.zero || Vector3.Distance(spawnPos, lastSpawnPosition) >= spawnSpacing)
            {
                SpawnStructure(spawnPos);
                lastSpawnPosition = spawnPos;
            }
        }
    }

    void SpawnStructure(Vector3 position)
    {
        GameObject newStructure = Instantiate(structurePrefab, position, Quaternion.identity);

        // Apply random variation
        float randomScale = 1f + Random.Range(-sizeVariation, sizeVariation);
        float randomGrowth = 1f + Random.Range(-growthVariation, growthVariation);

        ProceduralStructure ps = newStructure.GetComponent<ProceduralStructure>();
        if (ps != null)
        {
            ps.SetGrowthVariation(randomGrowth, randomScale);
            ps.StartGrowing();
        }
    }
}
