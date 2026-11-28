using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-1000)]
public class InputManager : MonoBehaviour
{
    public static PlayerInput PlayerInput;
    public static bool ContinueDialogueWasPressed;
    public static bool PauseWasPressed;

    InputAction _dialogueAction;
    InputAction _pauseAction;

    void Awake()
    {
        PlayerInput = GetComponent<PlayerInput>();

        _dialogueAction = PlayerInput.actions["DialogueContinue"];
        _pauseAction = PlayerInput.actions.FindAction("Pause", false);
    }

    void Update()
    {
        ContinueDialogueWasPressed = _dialogueAction.WasPressedThisFrame();
        PauseWasPressed = _pauseAction != null && _pauseAction.WasPressedThisFrame();
    }
}
