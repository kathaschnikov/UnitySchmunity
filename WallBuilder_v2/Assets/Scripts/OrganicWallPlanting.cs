using UnityEngine;
using System.Collections.Generic;

public class OrganicWallPlanting : MonoBehaviour
{
    [Header("Prefabs & Layers")]
    [SerializeField] private GameObject[] structurePrefabs;
    [SerializeField] private LayerMask groundLayer;

    [Header("Placement Settings")]
    [SerializeField] private float spawnInterval = 0.15f;
    [SerializeField] private float wallSnapTolerance = 0.2f;
    [SerializeField] private bool buildAlongZ = true; // toggle direction
    [SerializeField] private float scaleVariation = 0.5f;
    [SerializeField] private float baseScale = 1.5f;

    private Camera mainCam;
    private float spawnTimer;
    private List<Transform> spawnedStructures = new List<Transform>();

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        // Hold left mouse to "plant" structures
        if (Input.GetMouseButton(0))
        {
            spawnTimer += Time.deltaTime;
            if (spawnTimer >= spawnInterval)
            {
                TryPlant();
                spawnTimer = 0f;
            }
        }
    }

    void TryPlant()
    {
        if (structurePrefabs.Length == 0) return;

        Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, groundLayer))
        {
            Vector3 spawnPos = hit.point;

            // --- Snapping logic for wall formation ---
            if (spawnedStructures.Count > 0)
            {
                Transform last = spawnedStructures[spawnedStructures.Count - 1];
                Bounds lastBounds = GetBounds(last.gameObject);

                GameObject tempPrefab = structurePrefabs[Random.Range(0, structurePrefabs.Length)];
                Bounds newBounds = GetBounds(tempPrefab);

                float offset = (lastBounds.extents.z + newBounds.extents.z) - wallSnapTolerance;

                if (buildAlongZ)
                    spawnPos = last.position + new Vector3(0, 0, offset);
                else
                    spawnPos = last.position + new Vector3(offset, 0, 0);
            }

            // --- Spawn prefab ---
            GameObject prefab = structurePrefabs[Random.Range(0, structurePrefabs.Length)];
            GameObject instance = Instantiate(prefab, spawnPos, Quaternion.identity);
            instance.transform.localScale = Vector3.one * Random.Range(baseScale - scaleVariation, baseScale + scaleVariation);

            spawnedStructures.Add(instance.transform);
        }
    }

    private Bounds GetBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds bounds = new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer r in renderers)
            bounds.Encapsulate(r.bounds);
        return bounds;
    }
}

