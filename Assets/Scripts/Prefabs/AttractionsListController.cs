using System;
using UnityEngine;
using UnityEngine.UI;

public class AttractionsListController : MonoBehaviour
{
    public static AttractionsListController Instance { get; private set; }
    [SerializeField] private GameObject panel;

    [SerializeField] private Button CloseButton;
    [SerializeField] private Button BuyButton;

    private GameLogic gameLogic;
    private AttractionsBuyController referenceModal;
    private MapGUIController parentController;

    public static AttractionsListController Create(AttractionsListController prefab, MapGUIController parentController, Transform parent, bool visible = true, AttractionsBuyController buyModalChild = null)
    {

        if (Instance != null)
            return Instance;

        AttractionsListController controller = Instantiate(prefab, parent, false);
        if (!visible)
            controller.gameObject.SetActive(false);
        controller.referenceModal = buyModalChild;
        controller.parentController = parentController;

        return controller.GetComponent<AttractionsListController>();
    }

    private void Awake()
    {
        Instance = this;
        CloseButton.onClick.AddListener(Hide);
        BuyButton.onClick.AddListener(() =>
        {
            referenceModal.Toggle(gameLogic);
            Hide();
        }
        );
    }

    public void Toggle(GameLogic game)
    {
        if (panel.activeSelf)
        {
            Hide();
        }
        else
        {
            gameLogic = game;
            Show(game);
        }
    }

    public void Show(GameLogic game)
    {
        Debug.Log("Showing");
        gameLogic = game;
        panel.SetActive(true);
    }

    public void Hide()
    {
        Debug.Log("Hiding");
        panel.SetActive(false);
    }
}
