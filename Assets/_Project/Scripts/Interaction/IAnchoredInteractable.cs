using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// Optional: an interactable that says where its prompt marker should sit in the world
    /// (above a flame, on a rope at eye height). Others get the marker where the crosshair hits them.
    /// </summary>
    public interface IAnchoredInteractable
    {
        Vector3 PromptAnchor(Vector3 viewPoint);
    }
}
