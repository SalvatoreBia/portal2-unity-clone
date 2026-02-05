using UnityEngine;
using UnityEngine.UI;

public class GameMenuController : MonoBehaviour
{
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject uidPanel;
    [SerializeField] private GameObject deathPanel;

    [Header("Pointers")]
    [SerializeField] private Sprite[] crosshairSprites;
    [SerializeField] private Sprite[] portalPointerSprites;

    [SerializeField] private Image crosshairImage;
    [SerializeField] private Image portalPointerImage;

    [SerializeField] private LoadingDuck loadingDuck;

    [SerializeField] private LoadingTitle loadingTitle;

    public void StartLoading(float duration, string title)
    {
        SetLoadingPanel(true);
        SetPausePanel(false);
        SetUIDPanel(false);
        SetDeathPanel(false);

        if (loadingDuck != null)
        {
            loadingDuck.Play(duration);
        }

        if (loadingTitle != null)
        {
            if (title == null)
                loadingTitle.SetTitle();
            else
                loadingTitle.SetTitle(title);
        }

        Invoke("OnLoadingFinished", duration);
    }

    private void OnLoadingFinished()
    {
        Managers.GameMenu.StartGame();
    }

    public void SetLoadingPanel(bool active)
    {
        if (loadingPanel != null) loadingPanel.SetActive(active);
    }

    public bool IsLoading => loadingPanel != null && loadingPanel.activeSelf;
    public bool IsDeathPanelActive => deathPanel != null && deathPanel.activeSelf;

    public void SetPausePanel(bool active)
    {
        if (pausePanel != null) pausePanel.SetActive(active);
    }

    public void SetUIDPanel(bool active)
    {
        if (uidPanel != null) uidPanel.SetActive(active);
    }

    public void SetDeathPanel(bool active)
    {
        if (deathPanel != null) deathPanel.SetActive(active);
    }

    public void SetCrosshairIcon(bool active)
    {
        if (crosshairImage != null && crosshairSprites.Length >= 2)
        {
            crosshairImage.sprite = active ? crosshairSprites[1] : crosshairSprites[0];
        }
    }

    public void UpdatePortalIcons(bool bluePlaced, bool orangePlaced)
    {
        if (portalPointerImage == null || portalPointerSprites == null || portalPointerSprites.Length < 4) return;

        int index = (bluePlaced, orangePlaced) switch
        {
            (false, false) => 0,
            (true, false) => 1,
            (false, true) => 2,
            (true, true) => 3
        };

        portalPointerImage.sprite = portalPointerSprites[index];
    }
}
