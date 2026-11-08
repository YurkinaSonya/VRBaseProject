using System;
using UnityEngine;
using SectorMenu.Domain;

namespace SectorMenu.Unity
{
    /// <summary>Provided by the scene's composition root. The menu has no knowledge of an XR rig SDK.</summary>
    public sealed class ControllerMenuAnchors
    {
        public Transform Left { get; }
        public Transform Right { get; }
        public Transform Viewer { get; }

        public ControllerMenuAnchors(Transform left, Transform right, Transform viewer)
        {
            Left = left ? left : throw new ArgumentNullException(nameof(left));
            Right = right ? right : throw new ArgumentNullException(nameof(right));
            Viewer = viewer ? viewer : throw new ArgumentNullException(nameof(viewer));
        }

        public Transform For(ControllerHand hand) => hand == ControllerHand.Left ? Left : Right;
    }
}
