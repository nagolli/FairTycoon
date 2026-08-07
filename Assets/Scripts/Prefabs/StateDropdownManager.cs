using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;



public class StateDropdownManager : MonoBehaviour
{

    [SerializeField] private Button OpenCloseButton;
    [SerializeField] private Button OnButton;
    [SerializeField] private Button OffButton;
    [SerializeField] private Button DisassembleButton;
    [SerializeField] private Button AssembleButton;
    [SerializeField] private Button CancelButton;
    [SerializeField] private GameObject DropdownPanel;

    Func<IEnumerable<RideStates>> actionOnOn;
    Func<IEnumerable<RideStates>> actionOnOff;
    Func<IEnumerable<RideStates>> actionOnDisassemble;
    Func<IEnumerable<RideStates>> actionOnAssemble;
    Func<IEnumerable<RideStates>> actionOnCancel;
    Func<int> actionOnCloseParentDropdowns;

    public static StateDropdownManager Create(StateDropdownManager prefab, Transform parent,
        RideStates initialState,
        Func<RideStates[]> onOn, Func<RideStates[]> onOff, Func<RideStates[]> onDisassemble, Func<RideStates[]> onAssemble, Func<RideStates[]> onCancel, Func<int> onCloseParentDropdowns
    )
    {
        StateDropdownManager controller = Instantiate(prefab, parent, false);
        controller.Initialize(initialState, onOn, onOff, onDisassemble, onAssemble, onCancel, onCloseParentDropdowns);
        return controller.GetComponent<StateDropdownManager>();
    }

    public void Initialize(
    object initialState,
    Func<IEnumerable<RideStates>> onOn, Func<IEnumerable<RideStates>> onOff, Func<IEnumerable<RideStates>> onDisassemble,
    Func<IEnumerable<RideStates>> onAssemble, Func<IEnumerable<RideStates>> onCancel,
    Func<int> closeParentDropdowns
)
    {
        actionOnOn = onOn;
        actionOnOff = onOff;
        actionOnDisassemble = onDisassemble;
        actionOnAssemble = onAssemble;
        actionOnCancel = onCancel;
        actionOnCloseParentDropdowns = closeParentDropdowns;

        switch (initialState)
        {
            case RideStates s:
                SetState(s, s);
                break;

            case List<RideStates> list:
                SetState(list);
                break;
        }
        Bind(OnButton, actionOnOn);
        Bind(OffButton, actionOnOff);
        Bind(DisassembleButton, actionOnDisassemble);
        Bind(AssembleButton, actionOnAssemble);
        Bind(CancelButton, actionOnCancel);
    }


    public void SetState(List<RideStates> states)
    {
        // Cancel solo si hay cambios
        CancelButton.interactable = true;
        // Botones habilitados si ALGÚN estado lo permite
        OnButton.interactable = states.Any(s => CanTurnOn(s));
        OffButton.interactable = states.Any(s => CanTurnOff(s));
        DisassembleButton.interactable = states.Any(s => CanDisassemble(s));
        AssembleButton.interactable = states.Any(s => CanAssemble(s));
        ClosePanel();
    }

    // Reglas de transición (puedes ajustarlas)
    static private bool CanTurnOn(RideStates s) =>
        s == RideStates.Off;

    static private bool CanTurnOff(RideStates s) =>
        s == RideStates.On;

    static private bool CanDisassemble(RideStates s) =>
        s == RideStates.On || s == RideStates.Off || s == RideStates.Assembling;

    static private bool CanAssemble(RideStates s) =>
        s == RideStates.Disassembled || s == RideStates.Disassembling;


    static private readonly Dictionary<RideStates, (bool on, bool off, bool disassemble, bool assemble)> transitions =
    new()
    {
        { RideStates.Assembling,     (false, false, true,  false) },
        { RideStates.Broken,         (false, false, false, false) },
        { RideStates.Disassembling,  (false, false, false, true ) },
        { RideStates.Off,            (true,  false, true,  false) },
        { RideStates.On,             (false, true,  true,  false) },
        { RideStates.Disassembled,   (false, false, false, true ) },
    };

    public void SetState(RideStates next, RideStates prev)
    {
        CancelButton.interactable = next != prev;

        var t = transitions[next];
        OnButton.interactable = t.on;
        OffButton.interactable = t.off;
        DisassembleButton.interactable = t.disassemble;
        AssembleButton.interactable = t.assemble;

        ClosePanel();
    }


    public bool isOpened()
    {
        return DropdownPanel.activeSelf;
    }

    public void ClosePanel()
    {
        DropdownPanel.SetActive(false);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        OpenCloseButton.onClick.AddListener(() =>
        {
            bool currentState = DropdownPanel.activeSelf;
            actionOnCloseParentDropdowns?.Invoke();
            DropdownPanel.SetActive(!currentState);
        });
    }

    private void Bind(Button button, Func<IEnumerable<RideStates>> action)
    {
        button.onClick.AddListener(() =>
        {
            var res = action?.Invoke();
            if (res == null) return;
            switch (res)
            {
                case RideStates[] arr:
                    SetState(arr[0], arr[1]);
                    break;
                case List<RideStates> list:
                    SetState(list);
                    break;
                default:
                    break;
            }
        });
    }

    private void Awake()
    {
        // Crear un Canvas independiente para el dropdown
        Canvas dropdownCanvas = DropdownPanel.AddComponent<Canvas>();
        dropdownCanvas.overrideSorting = true;
        dropdownCanvas.sortingLayerName = "UI Top";
        dropdownCanvas.sortingOrder = 100;

        // Añadir GraphicRaycaster para que siga siendo interactivo
        DropdownPanel.AddComponent<GraphicRaycaster>();
    }
}
