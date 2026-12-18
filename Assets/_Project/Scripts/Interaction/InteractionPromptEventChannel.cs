using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Interaction
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Interaction Prompt Event Channel", fileName = "InteractionPromptEvent")]
    public sealed class InteractionPromptEventChannel : EventChannel<InteractionPrompt> { }
}
