using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class GridBuildingSystem : MonoBehaviour
{
    [Header("References")]
    public GridSystem gridSystem;
    [Tooltip("Add multiple wall prefabs here (e.g., normal wall, wall with window).")]
    public List<GameObject> wallPrefabs = new List<GameObject>();

    [Header("UI Control (Optional)")]
    public Button toggleButton;
    public TextMeshProUGUI buttonText;

    [Header("Settings")]
    public LayerMask groundMask = ~0;
    public LayerMask placementBlockMask;
    [SerializeField] private string structureLayerName = "Structure";

    private Camera mainCamera;
    private GameObject ghostObject;
    private Material ghostMaterial;
    private Quaternion currentRotation = Quaternion.identity;
    private bool canPlace = true;

    [Header("Runtime State")]
    public bool isActive = false;

    [Header("Destroy Mode")]
    public bool destroyMode = false;
    public KeyCode destroyKey = KeyCode.X;

    [Header("Wall Type Switching")]
    public KeyCode switchWallKey = KeyCode.Tab;
    private int currentWallIndex = 0;

    private bool isDragging = false;
    private Vector2Int startGridPos;
    private List<GameObject> ghostChain = new List<GameObject>();

    void Start()
    {
        mainCamera = Camera.main;

        if (wallPrefabs.Count == 0)
        {
            Debug.LogWarning("⚠️ No wall prefabs assigned to GridBuildingSystem!");
            return;
        }

        CreateGhost();

        if (ghostObject != null)
            ghostObject.SetActive(false);

        if (toggleButton == null)
            toggleButton = Object.FindFirstObjectByType<Button>(FindObjectsInactive.Include);
        if (buttonText == null && toggleButton != null)
            buttonText = toggleButton.GetComponentInChildren<TextMeshProUGUI>(true);

        if (toggleButton != null)
        {
            toggleButton.onClick.RemoveAllListeners();
            toggleButton.onClick.AddListener(OnToggleButtonClicked);
            UpdateUIButtonVisuals();
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(destroyKey))
        {
            destroyMode = !destroyMode;
            UpdateUIButtonVisuals();
        }

        // Switch wall type
        if (Input.GetKeyDown(switchWallKey))
        {
            CycleWallType();
        }

        if (!isActive)
        {
            if (ghostObject != null) ghostObject.SetActive(false);
            return;
        }

        if (ghostObject != null && !ghostObject.activeSelf)
            ghostObject.SetActive(true);

        HandleRotation();
        HandlePlacementInput();
        HandleMouseHover();
    }

    private GameObject CurrentWallPrefab => wallPrefabs.Count > 0 ? wallPrefabs[currentWallIndex] : null;

    private void CycleWallType()
    {
        if (wallPrefabs.Count <= 1) return;

        currentWallIndex = (currentWallIndex + 1) % wallPrefabs.Count;
        Debug.Log("🧱 Switched to wall type: " + CurrentWallPrefab.name);

        if (ghostObject != null)
            Destroy(ghostObject);

        if (ghostMaterial != null)
            Destroy(ghostMaterial);

        CreateGhost();
        UpdateUIButtonVisuals();
    }

    private void OnToggleButtonClicked() => ToggleBuildingSystem();

    public void ToggleBuildingSystem()
    {
        isActive = !isActive;
        if (ghostObject != null) ghostObject.SetActive(isActive);
        UpdateUIButtonVisuals();
    }

    public void UpdateUIButtonVisuals()
    {
        if (buttonText != null)
        {
            string mode = destroyMode ? " (Destroy)" : "";
            string wall = wallPrefabs.Count > 0 ? $" [{CurrentWallPrefab.name}]" : "";
            buttonText.text = (isActive ? "Building: ON" : "Building: OFF") + mode + wall;
        }
    }

    // ---------- GHOST CREATION ----------
    void CreateGhost()
    {
        if (CurrentWallPrefab == null) return;

        ghostObject = Instantiate(CurrentWallPrefab);
        ghostObject.name = "Ghost_" + CurrentWallPrefab.name;
        ghostMaterial = CreateGhostMaterialFromPrefab(CurrentWallPrefab, new Color(0.3f, 1f, 0.3f, 0.4f));
        ApplyGhostMaterial(ghostObject, ghostMaterial);
        ghostObject.SetActive(false);
    }

    // ---------- INPUT ----------
    void HandlePlacementInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (destroyMode)
            {
                TryDestroyWallUnderMouse();
                return;
            }

            if (TryGetGridPositionUnderMouse(out Vector2Int gridPos))
            {
                startGridPos = gridPos;
                isDragging = true;
            }
        }

        if (Input.GetMouseButtonUp(0) && isDragging)
        {
            PlaceWallChain();
            isDragging = false;
            ClearGhostChain();
        }
    }

    void TryDestroyWallUnderMouse()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hitInfo, 200f, placementBlockMask))
        {
            GameObject hitObject = hitInfo.collider.gameObject;

            int structureLayer = LayerMask.NameToLayer(structureLayerName);
            if (hitObject.layer == structureLayer || hitObject.transform.root.gameObject.layer == structureLayer)
            {
                Destroy(hitObject.transform.root.gameObject);
                Debug.Log("🗑️ Destroyed: " + hitObject.name);
            }
        }
    }

    void HandleMouseHover()
    {
        if (!isDragging)
            UpdateSingleGhost();
        else if (TryGetGridPositionUnderMouse(out Vector2Int currentGridPos))
            ShowGhostChain(startGridPos, currentGridPos);
    }

    // ---------- GHOST MOVEMENT ----------
    void UpdateSingleGhost()
    {
        if (ghostObject == null) return;
        if (!TryGetGridPositionUnderMouse(out Vector2Int gridPos)) return;

        Vector3 placePos = GetSnappedWallPosition(gridSystem.GetWorldPosition(gridPos.x, gridPos.y));
        ghostObject.transform.position = placePos;
        ghostObject.transform.rotation = currentRotation;
        canPlace = IsPlacementValid(placePos, currentRotation);
        UpdateGhostColor(canPlace);
    }

    void ShowGhostChain(Vector2Int start, Vector2Int end)
    {
        ClearGhostChain();

        GameObject prefab = CurrentWallPrefab;
        if (prefab == null) return;

        float yRot = Mathf.Round(currentRotation.eulerAngles.y) % 360f;
        (Vector3 halfExtents, _) = GetPrefabExtentsAndOffset(prefab);
        bool prefabAlongX = halfExtents.x > halfExtents.z;
        bool buildAlongZ = prefabAlongX ?
            (Mathf.Approximately(yRot, 90f) || Mathf.Approximately(yRot, 270f)) :
            (Mathf.Approximately(yRot, 0f) || Mathf.Approximately(yRot, 180f));

        Vector2Int delta = end - start;
        if (buildAlongZ) delta.x = 0; else delta.y = 0;

        int length = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) + 1;
        Vector2Int step = new Vector2Int(Mathf.Clamp(delta.x, -1, 1), Mathf.Clamp(delta.y, -1, 1));

        for (int i = 0; i < length; i++)
        {
            Vector2Int current = start + step * i;
            Vector3 pos = GetSnappedWallPosition(gridSystem.GetWorldPosition(current.x, current.y));

            GameObject ghostWall = Instantiate(prefab);
            ApplyGhostMaterial(ghostWall, ghostMaterial);
            ghostWall.transform.position = pos;
            ghostWall.transform.rotation = currentRotation;
            ghostChain.Add(ghostWall);
        }
    }

    void ClearGhostChain()
    {
        foreach (GameObject g in ghostChain) if (g != null) Destroy(g);
        ghostChain.Clear();
    }

    // ---------- PLACE WALL ----------
    void PlaceWallChain()
    {
        GameObject prefab = CurrentWallPrefab;
        if (prefab == null) return;

        int structureLayer = LayerMask.NameToLayer(structureLayerName);
        foreach (GameObject g in ghostChain)
        {
            GameObject wall = Instantiate(prefab, g.transform.position, g.transform.rotation);
            if (structureLayer >= 0) SetLayerRecursively(wall, structureLayer);
        }
    }

    void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform t in obj.transform)
            SetLayerRecursively(t.gameObject, layer);
    }

    // ---------- OTHER HELPERS ----------
    void HandleRotation()
    {
        if (Input.GetKeyDown(KeyCode.R))
            currentRotation *= Quaternion.Euler(0, 90, 0);
    }

    bool TryGetGridPositionUnderMouse(out Vector2Int gridPos)
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hitInfo, 100f, groundMask))
        {
            Vector3 hitPoint = hitInfo.point;
            gridPos = gridSystem.GetGridPosition(hitPoint);
            return gridSystem.IsWithinGrid(gridPos.x, gridPos.y);
        }

        gridPos = Vector2Int.zero;
        return false;
    }

    Vector3 GetSnappedWallPosition(Vector3 gridWorldPos)
    {
        GameObject prefab = CurrentWallPrefab;
        if (prefab == null) return gridWorldPos;

        (Vector3 halfExtents, Vector3 offset) = GetPrefabExtentsAndOffset(prefab);
        float wallLength = Mathf.Max(halfExtents.x, halfExtents.z) * 2f;

        float offsetAmount = wallLength / 2f;
        float yRot = Mathf.Round(currentRotation.eulerAngles.y) % 360f;

        Vector3 offsetVec = Vector3.zero;
        if (Mathf.Approximately(yRot, 0f)) offsetVec = new Vector3(0, 0, -offsetAmount);
        else if (Mathf.Approximately(yRot, 90f)) offsetVec = new Vector3(-offsetAmount, 0, 0);
        else if (Mathf.Approximately(yRot, 180f)) offsetVec = new Vector3(0, 0, offsetAmount);
        else if (Mathf.Approximately(yRot, 270f)) offsetVec = new Vector3(offsetAmount, 0, 0);

        Renderer rend = prefab.GetComponentInChildren<Renderer>();
        float prefabBottomY = rend.bounds.min.y - prefab.transform.position.y;
        Vector3 yAlign = new Vector3(0, -prefabBottomY, 0);

        return gridWorldPos + offsetVec + yAlign;
    }

    bool IsPlacementValid(Vector3 position, Quaternion rotation)
    {
        GameObject prefab = CurrentWallPrefab;
        if (prefab == null) return false;

        (Vector3 halfExtents, Vector3 offset) = GetPrefabExtentsAndOffset(prefab);
        Vector3 worldCenter = position + rotation * offset;

        float shrink = Mathf.Min(halfExtents.x, halfExtents.z) * 0.6f;
        Vector3 adjustedExtents = new Vector3(
            Mathf.Max(halfExtents.x - shrink, 0),
            halfExtents.y,
            Mathf.Max(halfExtents.z - shrink, 0)
        );

        Collider[] hits = Physics.OverlapBox(worldCenter, adjustedExtents, rotation, placementBlockMask);
        foreach (Collider hit in hits)
        {
            if (!hit.enabled) continue;
            if (ghostObject != null && hit.transform.IsChildOf(ghostObject.transform)) continue;
            if (!hit.bounds.Contains(worldCenter)) continue;
            return false;
        }

        return true;
    }

    (Vector3, Vector3) GetPrefabExtentsAndOffset(GameObject prefab)
    {
        Collider col = prefab.GetComponentInChildren<Collider>();
        if (col != null) return (col.bounds.extents, col.bounds.center - prefab.transform.position);

        Renderer r = prefab.GetComponentInChildren<Renderer>();
        if (r != null) return (r.bounds.extents, r.bounds.center - prefab.transform.position);

        return (Vector3.one * 0.5f, Vector3.zero);
    }

    void UpdateGhostColor(bool valid)
    {
        if (ghostMaterial == null) return;
        Color targetColor = destroyMode
            ? new Color(0.7f, 0.3f, 1f, 0.25f)
            : valid ? new Color(0.3f, 1f, 0.3f, 0.4f) : new Color(1f, 0.3f, 0.3f, 0.4f);
        ghostMaterial.color = Color.Lerp(ghostMaterial.color, targetColor, Time.deltaTime * 10f);
    }

    Material CreateGhostMaterialFromPrefab(GameObject prefab, Color tint)
    {
        Renderer baseRenderer = prefab.GetComponentInChildren<Renderer>();
        Material sourceMat = baseRenderer ? baseRenderer.sharedMaterial : new Material(Shader.Find("Standard"));
        Material ghostMat = new Material(sourceMat);
        ghostMat.color = tint;
        MakeMaterialTransparent(ghostMat);
        return ghostMat;
    }

    void MakeMaterialTransparent(Material mat)
    {
        mat.SetFloat("_Mode", 3);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = 3000;
    }

    void ApplyGhostMaterial(GameObject obj, Material mat)
    {
        foreach (Renderer r in obj.GetComponentsInChildren<Renderer>())
            r.material = mat;

        // Only disable colliders on the ghost, not the prefab asset
        foreach (Collider c in obj.GetComponentsInChildren<Collider>())
            c.enabled = false;
    }
}

