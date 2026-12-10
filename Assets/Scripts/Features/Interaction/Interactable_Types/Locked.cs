using UnityEngine;

public class Locked : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt;

    public string InteractionPrompt => prompt;

    public bool Interact(Interactor interactor)
    {
        Debug.Log("Interacted with locked object");
        return true;
    }
}
