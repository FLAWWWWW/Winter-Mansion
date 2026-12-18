using UnityEngine;
using UnityEngine.InputSystem;

public class Interactor : MonoBehaviour
{
    [SerializeField] private Transform interactionPoint;
    [SerializeField] private float interactionRadius = 0.5f;
    [SerializeField] private LayerMask interactableMask;

    private readonly Collider[] colliders = new Collider[3];
    [SerializeField] private int numFoundColliders;

    [SerializeField] private HoverController hoverController;

    [SerializeField] private InteractionPromptController promptController;


    void Update()
    {
        if (InputModeController.Instance != null && InputModeController.Instance.Mode != InputMode.Explore)
        {
            hoverController?.ClearOutlines(this);
            if (promptController != null) promptController.Hide();
            return;
        }

        if (interactionPoint == null)
            return;
        
        // Туториал может запретить взаимодействие.
        if (InputModeController.Instance != null && !InputModeController.Instance.IsActionAllowed("Interact"))
        {
            hoverController?.ClearOutlines(this);
            if (promptController != null) promptController.Hide();
            return;
        }

        numFoundColliders = Physics.OverlapSphereNonAlloc(
            interactionPoint.position, 
            interactionRadius, 
            colliders, 
            interactableMask);
        
        IInteractable foundInteractable = null;
        GameObject targetObject = null;

        for (int i = 0; i < numFoundColliders; i++)
        {
            if (colliders[i] == null) 
                continue;

            IInteractable interactable = colliders[i].GetComponent<IInteractable>();

            if (interactable == null)
                continue;

            foundInteractable = interactable;
            targetObject = colliders[i].gameObject;

            break;
        }

        if (foundInteractable != null)
        {
            hoverController?.SetOutlines(
                this,
                new[] {targetObject}
                );
            if (promptController != null) promptController.Show(targetObject);

            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
            {
                foundInteractable.Interact(this);
            }
        }
        else
        {
            hoverController?.ClearOutlines(this);
            if (promptController != null) promptController.Hide();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (interactionPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            interactionPoint.position,
            interactionRadius);
    }

}
