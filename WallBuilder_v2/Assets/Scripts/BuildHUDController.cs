using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BuildHUDController : MonoBehaviour
{
    public GridBuildingSystem buildSystem;
    public Button buildButton;
    public Button destroyButton;
    public TextMeshProUGUI buildText;
    public TextMeshProUGUI destroyText;

    void Start()
    {
        // Auto-wire if not assigned
        if (buildSystem == null)
            buildSystem = FindFirstObjectByType<GridBuildingSystem>(FindObjectsInactive.Include);

        // Setup button listeners
        buildButton.onClick.AddListener(OnBuildClicked);
        destroyButton.onClick.AddListener(OnDestroyClicked);

        UpdateUI();
    }

    void OnBuildClicked()
    {
        buildSystem.ToggleBuildingSystem();
        UpdateUI();
    }

    void OnDestroyClicked()
    {
        buildSystem.destroyMode = !buildSystem.destroyMode;
        buildSystem.UpdateUIButtonVisuals(); // refresh internal visuals
        UpdateUI();
    }

    void Update()
    {
        // Sync when toggled via key (like X or B)
        UpdateUI();
    }

    void UpdateUI()
    {
        if (buildSystem == null) return;

        // Build button
        bool active = buildSystem.isActive;
        buildText.text = active ? "Build: ON" : "Build: OFF";
        var bc = buildButton.colors;
        bc.normalColor = active ? new Color(0.2f, 0.8f, 0.2f) : new Color(0.4f, 0.4f, 0.4f);
        buildButton.colors = bc;
        buildButton.targetGraphic.color = bc.normalColor;

        // Destroy button
        bool destroy = buildSystem.destroyMode;
        destroyText.text = destroy ? "Destroy: ON" : "Destroy: OFF";
        var dc = destroyButton.colors;
        dc.normalColor = destroy ? new Color(0.9f, 0.2f, 0.2f) : new Color(0.4f, 0.4f, 0.4f);
        destroyButton.colors = dc;
        destroyButton.targetGraphic.color = dc.normalColor;
    }
}
