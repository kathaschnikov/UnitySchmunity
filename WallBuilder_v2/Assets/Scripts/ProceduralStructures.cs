using UnityEngine;

public class ProceduralStructure : MonoBehaviour
{
    [SerializeField] private GameObject visualPrefab;
    [SerializeField] private float baseGrowthSpeed = 1f;
    [SerializeField] private float baseMaxScale = 1f;
    [SerializeField] private bool autoStopAtMax = true;

    private bool isGrowing = false;
    private Transform visualInstance;
    private float growthSpeed;
    private float maxScale;

    void Start()
    {
        if (visualPrefab != null)
        {
            GameObject visual = Instantiate(visualPrefab, transform);
            visual.transform.localPosition = Vector3.zero;
            visualInstance = visual.transform;
        }

        growthSpeed = baseGrowthSpeed;
        maxScale = baseMaxScale;
    }

    void Update()
    {
        if (isGrowing && visualInstance != null)
        {
            Grow();
        }
    }

    public void StartGrowing() => isGrowing = true;
    public void StopGrowing() => isGrowing = false;

    public void SetGrowthVariation(float growthMult, float scaleMult)
    {
        growthSpeed = baseGrowthSpeed * growthMult;
        maxScale = baseMaxScale * scaleMult;
    }

    private void Grow()
    {
        Vector3 scale = visualInstance.localScale;
        scale += Vector3.one * growthSpeed * Time.deltaTime;
        visualInstance.localScale = scale;

        // Stop automatically when near max
        if (autoStopAtMax && scale.x >= maxScale)
        {
            visualInstance.localScale = Vector3.one * maxScale;
            isGrowing = false;
        }
    }
}
