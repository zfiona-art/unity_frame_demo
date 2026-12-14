using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using FrameWork.UI;
using UnityEngine;

namespace Manager
{
    public interface IPoolItem
    {
        void OnSpawn() { }
        void OnRecycle();
    }

    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class ObjectPoolMgr : MonoBehaviour
    {
        private sealed class Pool
        {
            public RectTransform Template;
            public PoolRule Rule;
            public readonly Stack<RectTransform> Idle = new();
        }

        public static ObjectPoolMgr Instance { get; private set; }
        private readonly Dictionary<(string package, string path), Pool> pools = new();
        // Disabled pages still own their items. Only an explicit Release makes them available.
        private readonly Dictionary<GameObject, Pool> rented = new();
        public int ActiveCount => rented.Count;
        public bool IsRented(Component item) => item && rented.ContainsKey(item.gameObject);

        private void Awake() => Instance = this;

        public UniTask Init() => GameAssets.PrewarmItems(this);

        public async UniTask Warm<T>() where T : Component
        {
            var rule = ConfigManager.Instance.PoolFor(typeof(T).Name);
            int count = Mathf.Min(rule.warm, rule.maxIdle);
            if (count <= 0)
                return;
            string path = GameAssets.ItemPath<T>();
            var template = await GameAssets.PreloadItemPrefab<T>();
            if (!this || !template) return;
            var pool = Register(GameAssets.PackageName, path, template);
            while (pool.Idle.Count < count)
                pool.Idle.Push(Create(pool));
        }

        private Pool Register(string package, string path, RectTransform template)
        {
            if (pools.TryGetValue((package, path), out var existing)) return existing;
            var pool = new Pool { Template = template, Rule = ConfigManager.Instance.PoolFor(template.name) };
            pools.Add((package, path), pool);
            return pool;
        }

        private RectTransform Create(Pool pool)
        {
            var rect = Instantiate(pool.Template, transform, false);
            rect.gameObject.SetActive(false);
            if (Localization.localizationHasBeenSet)
                LocalizationMgr.Instance.LocalizeNode(rect.gameObject);
            UIManager.Instance.SetLayerRecursively(rect.gameObject, LayerMask.NameToLayer("UI"));
            return rect;
        }

        public T Get<T>(string package, string path, Transform parent) where T : Component
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            if (!pools.TryGetValue((package, path), out var pool))
                pool = Register(package, path, GameAssets.LoadItemPrefab<T>(package, path));
            var template = pool.Template;
            if (!template.TryGetComponent<T>(out _))
                throw new InvalidOperationException($"Missing {typeof(T).Name} on {path}");
            RectTransform rect = null;
            while (!rect && pool.Idle.Count > 0)
                rect = pool.Idle.Pop();
            if (!rect) rect = Create(pool);
            rect.SetParent(parent, false);
            rect.anchorMin = template.anchorMin;
            rect.anchorMax = template.anchorMax;
            rect.pivot = template.pivot;
            rect.sizeDelta = template.sizeDelta;
            rect.anchoredPosition3D = template.anchoredPosition3D;
            rect.localRotation = template.localRotation;
            rect.localScale = template.localScale;
            rect.name = template.name;
            rented.Add(rect.gameObject, pool);
            rect.gameObject.SetActive(true);
            var item = rect.GetComponent<T>();
            if (item is IPoolItem reusable)
                reusable.OnSpawn();
            return item;
        }

        public void Release(Component item)
        {
            if (!item || !rented.Remove(item.gameObject, out var pool)) return;
            var rect = (RectTransform)item.transform;
            if (rect.TryGetComponent<IPoolItem>(out var reset))
                reset.OnRecycle();
            ReleaseChildren(rect);
            rect.gameObject.SetActive(false);
            rect.SetParent(transform, false);
            if (pool.Idle.Count < pool.Rule.maxIdle)
                pool.Idle.Push(rect);
            else
                Destroy(rect.gameObject);
        }

        public void ReleaseChildren(Transform parent)
        {
            if (!parent) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (rented.ContainsKey(child.gameObject)) Release(child);
                else ReleaseChildren(child);
            }
        }

        public GameObject Get<T>() where T : Component =>
            Get<T>(GameAssets.PackageName, GameAssets.ItemPath<T>(), transform).gameObject;

        public void Release<T>(GameObject obj)
        {
            if (obj) Release(obj.transform);
        }

        public void Clear() => ClearIdle();

        public void ClearPool<T>() where T : Component =>
            ClearPool((GameAssets.PackageName, GameAssets.ItemPath<T>()));

        public void ClearIdle()
        {
            foreach (var key in new List<(string, string)>(pools.Keys))
                ClearPool(key);
        }

        private void ClearPool((string package, string path) key)
        {
            if (!pools.TryGetValue(key, out var pool))
                return;
            while (pool.Idle.Count > 0)
            {
                var idle = pool.Idle.Pop();
                if (idle)
                    Destroy(idle.gameObject);
            }
            if (rented.ContainsValue(pool))
                return;
            pools.Remove(key);
            GameAssets.ReleaseTemplate(key);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                GameAssets.ReleaseItemPrefabs();
            }
            pools.Clear();
            rented.Clear();
        }
    }
}
