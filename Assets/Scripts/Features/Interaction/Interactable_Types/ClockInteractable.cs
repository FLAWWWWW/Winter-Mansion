using UnityEngine;

public class ClockInteractable : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] private string prompt = "Open clock";

    [SerializeField] private ClockPuzzle clockPuzzle;


    [Header("Camera Transition")]
    [SerializeField] private ClockCameraTransition _cameraTransition;


    public string InteractionPrompt => prompt;


    public bool Interact(Interactor interactor)
    {
        if (clockPuzzle == null)
        {
            Debug.LogError(
                "ClockPuzzle is not assigned!",
                gameObject
            );

            return false;
        }


        // Do not start another interaction
        // while the camera is moving or the puzzle is open.

        if (_cameraTransition != null &&
            _cameraTransition.IsBusy)
        {
            return false;
        }


        // If the camera transition is assigned,
        // first move the camera to the clock.
        // The puzzle opens after the camera arrives.

        if (_cameraTransition != null)
        {
            bool started = _cameraTransition.FocusOnClock(
                clockPuzzle.OpenPuzzle
            );

            if (!started)
            {
                Debug.LogWarning(
                    "Clock camera transition could not start. " +
                    "Opening puzzle without cinematic movement.",
                    gameObject
                );

                clockPuzzle.OpenPuzzle();
            }
        }
        else
        {
            // Fallback: preserve the old interaction
            // if no camera transition is assigned.

            clockPuzzle.OpenPuzzle();
        }


        return true;
    }


    public void DisableInteraction()
    {
        gameObject.layer = 0;
    }
}