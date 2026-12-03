using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// One slab. Static (kinematic) while it is part of the tower or sliding,
    /// and a real physics body when it is a falling cut-off piece.
    /// </summary>
    public class Block : MonoBehaviour
    {
        public MeshRenderer Renderer { get; private set; }
        Rigidbody body;

        public void Init(MeshRenderer meshRenderer, Rigidbody rigidbody)
        {
            Renderer = meshRenderer;
            body = rigidbody;
            body.isKinematic = true;
        }

        public void MakeStatic()
        {
            if (!body.isKinematic)
            {
                SetVelocity(Vector3.zero);
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            // Interpolation would fight with code that moves the transform directly.
            body.interpolation = RigidbodyInterpolation.None;
        }

        public void MakeFalling()
        {
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.WakeUp();
        }

        void SetVelocity(Vector3 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = velocity;
#else
            body.velocity = velocity;
#endif
        }
    }
}
