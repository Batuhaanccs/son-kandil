using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>One painted page of the tale and the words read over it.</summary>
    [Serializable]
    public struct TalePanel
    {
        public Texture picture;
        [TextArea] public string words;
    }
}
