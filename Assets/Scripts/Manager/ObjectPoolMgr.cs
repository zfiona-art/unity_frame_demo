using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using YooAsset;

namespace Manager
{
    public class ObjectPoolMgr : MonoBehaviour
    {
        protected static ObjectPoolMgr instance = null;
        public static ObjectPoolMgr Instance
        {
            get { return instance; }
        }

        [SerializeField] private int initSize = 5;
        private Dictionary<Type, List<GameObject>> pools = new();
        public Dictionary<Type, GameObject> Templates = new();
        private Dictionary<Type, AssetHandle> _templateHandles = new();
        bool isDestory = false;

        void Awake()
        {
            instance = this;
        }

        public async UniTask Init()
        {
            // pools.Add(typeof(TestPoolItem), new List<GameObject>());
            await UniTask.WhenAll(
                // InitPool<TestPoolItem>("Game_TestPoolItem", transform)
            );
            
        }

        private async UniTask InitPool<T>(string packageName, Transform parent)
        {
            if (isDestory) return;
            var handle = YooAssets.LoadAssetAsync<GameObject>(packageName);
            await handle;
            var template = handle.GetAssetObject<GameObject>();
            if (!Templates.ContainsKey(typeof(T))) Templates.Add(typeof(T), template);
            if (!_templateHandles.ContainsKey(typeof(T))) _templateHandles.Add(typeof(T), handle);
            for (int i = 0; i < initSize; i++)
            {
                var item = Instantiate(template, parent);
                item.SetActive(false);
                pools[typeof(T)].Add(item);
            }
        }

        private async UniTask InitCountPool<T>(string packageName, Transform parent, int count)
        {
            if (isDestory) return;
            var handle = YooAssets.LoadAssetAsync<GameObject>(packageName);
            await handle;
            var template = handle.GetAssetObject<GameObject>();
            if (!Templates.ContainsKey(typeof(T))) Templates.Add(typeof(T), template);
            if (!_templateHandles.ContainsKey(typeof(T))) _templateHandles.Add(typeof(T), handle);
            for (int i = 0; i < count; i++)
            {
                var item = Instantiate(template, parent);
                item.SetActive(false);
                pools[typeof(T)].Add(item);
            }
        }

        public GameObject Get<T>()
        {
            if (isDestory) return null;
            if (!pools.ContainsKey(typeof(T))) throw new Exception(typeof(T).Name + " Pool Not Initialized");
            var pool = pools[typeof(T)];
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].activeSelf)
                {
                    pool[i].SetActive(true);
                    return pool[i];
                }
            }
            if (pool.Count == 0) return null;
            var go = Instantiate(Templates[typeof(T)], pool[0].transform.parent);
            pool.Add(go);
            return go;
        }

        public void Release<T>(GameObject obj)
        {
            if (isDestory) return;
            if (!pools.ContainsKey(typeof(T))) return;
            if (pools[typeof(T)].Contains(obj))
            {
                obj.SetActive(false);
                obj.transform.SetParent(transform);
            }
        }

        public void Clear()
        {
            foreach (var pool in pools.Values)
            {
                for (int i = pool.Count - 1; i >= 0; i--)
                {
                    Destroy(pool[i]);
                    pool.RemoveAt(i);
                }
            }
        }

        public void ClearPool<T>()
        {
            if (isDestory) return;
            if (pools.ContainsKey(typeof(T)))
            {
                var pool = pools[typeof(T)];
                for (int i = pool.Count - 1; i >= 0; i--)
                {
                    if (pool[i] != null)
                        Destroy(pool[i]);
                }
                pool.Clear();
            }
        }
        private void OnDestroy()
        {
            foreach (var handle in _templateHandles.Values)
                handle?.Release();
            _templateHandles.Clear();
            Clear();
            isDestory = true;
        }
    }
}
struct TestPoolItem { }