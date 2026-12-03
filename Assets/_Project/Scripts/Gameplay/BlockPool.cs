using System.Collections.Generic;
using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Re-uses block GameObjects instead of creating and destroying them, so a
    /// long run does not cause garbage-collection hitches. Colours are set with a
    /// MaterialPropertyBlock, so every block shares one material (no material copies).
    /// Falling pieces are handed back automatically after a delay.
    /// </summary>
    public class BlockPool : MonoBehaviour
    {
        [SerializeField] Material blockMaterial;
        [SerializeField] int prewarm = 32;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP
        static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

        struct TimedRelease
        {
            public Block Block;
            public float Time;
        }

        readonly Stack<Block> free = new Stack<Block>();
        readonly Queue<TimedRelease> falling = new Queue<TimedRelease>();
        MaterialPropertyBlock props;

        void Awake()
        {
            props = new MaterialPropertyBlock();
            for (int i = 0; i < prewarm; i++)
            {
                Block block = Create();
                block.gameObject.SetActive(false);
                free.Push(block);
            }
        }

        void Update()
        {
            // Every entry has the same lifetime, so the queue is always in time order:
            // we only ever need to look at the front. Costs nothing when empty.
            while (falling.Count > 0 && falling.Peek().Time <= Time.time)
            {
                Release(falling.Dequeue().Block);
            }
        }

        public Block Get(Vector3 position, Vector3 size, Color color)
        {
            Block block = free.Count > 0 ? free.Pop() : Create();
            Transform t = block.transform;
            t.SetPositionAndRotation(position, Quaternion.identity);
            t.localScale = size;
            block.MakeStatic();
            Paint(block, color);
            block.gameObject.SetActive(true);
            return block;
        }

        public void Paint(Block block, Color color)
        {
            props.SetColor(BaseColorId, color);
            props.SetColor(ColorId, color);
            block.Renderer.SetPropertyBlock(props);
        }

        public void Release(Block block)
        {
            block.MakeStatic();
            block.gameObject.SetActive(false);
            free.Push(block);
        }

        /// <summary>Make a block fall now and return it to the pool after <paramref name="lifetime"/> seconds.</summary>
        public void Drop(Block block, float lifetime)
        {
            block.MakeFalling();
            falling.Enqueue(new TimedRelease { Block = block, Time = Time.time + lifetime });
        }

        /// <summary>Return every falling piece at once (used when a new run starts).</summary>
        public void ReleaseAllFalling()
        {
            while (falling.Count > 0) Release(falling.Dequeue().Block);
        }

        Block Create()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube); // comes with a BoxCollider
            go.name = "Block";
            go.transform.SetParent(transform, false);

            MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = blockMaterial;

            Rigidbody body = go.AddComponent<Rigidbody>();
            Block block = go.AddComponent<Block>();
            block.Init(meshRenderer, body);
            return block;
        }
    }
}
