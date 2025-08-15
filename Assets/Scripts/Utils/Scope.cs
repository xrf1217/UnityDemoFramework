using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Utils
{
    
    /// <summary>
    /// 资源加载和资源生命周期管理,同时用于统一管理协程
    /// </summary>
    public class Scope : IDisposable
    {
        public readonly string Name;

        private readonly List<Scope> _children = new();

        private readonly List<GameObject> _instantiatedObjects = new();

        private readonly Dictionary<string, SceneInstance> _loadedScenes = new();

        private readonly List<object> _loadedAssets = new();

        private readonly List<CancellationTokenSource> _cancellationTokenSources = new();
        
        private readonly CancellationTokenSource _cancellationTokenSource = new();

        private readonly List<Coroutine> _runningCoroutines = new();
        /// <summary>
        /// 协程挂载的对象
        /// <see cref="StartCoroutine"/>，<see cref="StopCoroutine"/>
        /// </summary>
        public  GameObject? RootGameObject;
        
        /// <summary>
        /// 已释放的资源数量
        /// </summary>
        public int ReleasedAssetsCount { get; private set; }

        /// <summary>
        /// 加载的最大重试次数
        /// </summary>
        public static int MaxRetryCount = 10;
        
        /// <summary>
        /// <see cref="Dispose"/>时，会取消此token。后续的调用会返回一个已取消的token,目前这个只用于场景卸载。
        /// </summary>
        public CancellationToken CancellationToken => _disposed ? new CancellationToken(true) : _cancellationTokenSource.Token;
            
        private bool _disposed;

        
#if UNITY_EDITOR
        public interface ITracker {
            public void OnLoad(string address, string[] deps);
        }

        public static ITracker? Tracker;
#endif
        
        public Scope(string name)
        {
            Name = name;
        }

        public override string ToString()
        {
            return $"Name:{Name},ChildCount:{_children.Count}";
        }
        

        #region Asset API
        
        /// <summary>
        /// 加载资源
        /// </summary>
        public async UniTask<T> LoadAssetAsync<T>(string address) where T : Object
        {
            if (_disposed) throw new ObjectDisposedException(nameof(Scope));
            var source = new CancellationTokenSource();
            _cancellationTokenSources.Add(source);
            return await RunWithRetry($"LoadAsset:{address}", async () =>
            {
                //提前检测 key 是否存在
                var loc = TryGetResourceLocation<T>(address);
                if (loc == null)
                    throw new InvalidOperationException($"Asset not found: {address}");
                var handle = Addressables.LoadAssetAsync<T>(address);
                var asset = await handle.ToUniTask(cancellationToken: source.Token);
                _loadedAssets.Add(asset);
                return asset;
            });
        }

        /// <summary>
        /// 实例化 GameObject
        /// </summary>
        public async UniTask<GameObject> InstantiateAsync(string address, Transform parent = null)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(Scope));

            var source = new CancellationTokenSource();
            _cancellationTokenSources.Add(source);
            return await RunWithRetry($"Instantiate:{address}", async () =>
            {
                //提前检测 key 是否存在
                var loc =  TryGetResourceLocation<GameObject>(address);
                if (loc == null )
                    throw new InvalidOperationException($"Asset not found: {address}");
                var handle = Addressables.InstantiateAsync(address, parent);
                var go = await handle.ToUniTask(cancellationToken: source.Token);
                _instantiatedObjects.Add(go);
                return go;
            });
        }
        
        /// <summary>
        /// 加载场景
        /// </summary>
        public async UniTask<Scene> LoadSceneAsync(
            string address,
            LoadSceneMode mode = LoadSceneMode.Single,
            bool activateOnLoad = true,
            int priority = 100,
            IProgress<float> progress = null)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(Scope));
            
            var source = new CancellationTokenSource();
            _cancellationTokenSources.Add(source);

            return await RunWithRetry($"LoadScene:{address}", async () =>
            {
                //提前检测 key 是否存在
                var loc =TryGetResourceLocation<Scene>(address);
                if (loc == null)
                    throw new InvalidOperationException($"Asset not found: {address}");
                var handle = Addressables.LoadSceneAsync(address, mode, activateOnLoad, priority);
                var sceneInstance = await handle.ToUniTask(progress, cancellationToken: source.Token);
                _loadedScenes[address] = sceneInstance;
                return sceneInstance.Scene;
            });

        }

        /// <summary>
        /// 卸载场景
        /// </summary>
        public async UniTask UnloadSceneAsync(string address, UnloadSceneOptions options = UnloadSceneOptions.None)
        {
            if (_loadedScenes.TryGetValue(address, out var sceneInstance))
            {
                await Addressables.UnloadSceneAsync(sceneInstance, options).ToUniTask(cancellationToken: CancellationToken);
                _loadedScenes.Remove(address);
                ReleasedAssetsCount++;
            }
        }

        /// <summary>
        /// 卸载单个资源
        /// </summary>
        public void ReleaseAsset(object asset)
        {
            if (asset != null)
            {
                Addressables.Release(asset);
                _loadedAssets.Remove(asset);
                ReleasedAssetsCount++;
            }
        }

        /// <summary>
        /// 卸载实例化的对象
        /// </summary>
        public void ReleaseInstance(GameObject go)
        {
            if (go != null)
            {
                Addressables.ReleaseInstance(go);
                _instantiatedObjects.Remove(go);
                ReleasedAssetsCount++;
            }
        }

        public Scope CreateChild(string name) {
            var child = new Scope(name);
            _children.Add(child);
            return child;
        }
        /// <summary>
        /// 清理所有已加载资源
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var  runningCoroutine in _runningCoroutines)
            {
                StopCoroutine(runningCoroutine);
            }
            _runningCoroutines.Clear();
          
            foreach (var go in _instantiatedObjects)
            {
                if (go != null)
                    Addressables.ReleaseInstance(go);
            }

            ReleasedAssetsCount += _instantiatedObjects.Count;
            _instantiatedObjects.Clear();

            foreach (var asset in _loadedAssets)
            {
                if (asset != null)
                    Addressables.Release(asset);
            }

            ReleasedAssetsCount += _loadedAssets.Count;
            _loadedAssets.Clear();
            
            foreach (var source in _cancellationTokenSources)
            {
                source.Cancel();
                source.Dispose();
            }
            _cancellationTokenSources.Clear();
            
            _cancellationTokenSource.Cancel();
            _cancellationTokenSource.Dispose();
            foreach (var loadedScene in _loadedScenes.Values)
            {
                if (loadedScene.Scene.IsValid() && loadedScene.Scene.isLoaded)
                {
                      Addressables.UnloadSceneAsync(loadedScene);
                }
            }

            ReleasedAssetsCount += _loadedScenes.Count;
            _loadedScenes.Clear();
            var errors = new List<Exception>();
            foreach (var child in _children) {
                try {
                    child.Dispose();
                }
                catch (Exception e) {
                    errors.Add(e);
                }
            }

            if (errors.Count != 0) {
                throw new AggregateException("error occured during disposing child scope", errors);
            }
        }

        #endregion
        #region Asset Helper

        private static async UniTask<T> RunWithRetry<T>(string name, Func<UniTask<T>> action)
        {
            var max = MaxRetryCount;
            var current = 0;
            Exception error = null;

            while (current < max)
            {
                try
                {
                    return await action();
                }
                catch (Exception e)
                {
                    if (e.IsOperationCanceledException()) throw; // 任务被取消直接抛出

                    error = e;
                    current++;

                    if (current < max)
                    {
                        var delay = Application.internetReachability == NetworkReachability.NotReachable ? 3000 : 500;
                        Debug.LogWarning($"[Scope] {name} failed. retrying {current}/{max} after {delay}ms. Error: {e.Message}");
                        await UniTask.Delay(delay, true);
                    }
                }
            }

            throw error;
        }
        
        public IResourceLocation? TryGetResourceLocation<T>(string key) {
            IResourceLocation? loc = null;
            if (loc == null) {
                var handle = Addressables.LoadResourceLocationsAsync(key, type: typeof(T));
                try {
                    // 在加载完Catalog之后，调用LoadResourceLocationsAsync应该是同步的
                    if (!handle.IsDone) throw new Exception($"{nameof(Addressables)}.{nameof(Addressables.LoadResourceLocationsAsync)} should behave synchronously");
                    loc = handle.Result.FirstOrDefault();
                }
                finally {
                    Addressables.Release(handle);
                }
            }
#if UNITY_EDITOR
            if (loc != null) {
                Tracker?.OnLoad(key, loc.Dependencies.Select(it => it.PrimaryKey).ToArray());
            }
#endif
            return loc;
        }

        #endregion
        
        #region CoroutineAPI

        public Coroutine StartCoroutine(IEnumerator action)
        {
            if (RootGameObject == null || !RootGameObject)
            {
                throw new Exception("StartCoroutine No RootGameObject");
            }

            var coroutine =
                (RootGameObject.GetComponent<CoroutineRunner>() ?? RootGameObject.AddComponent<CoroutineRunner>())
                .StartCoroutine(action);
            _runningCoroutines.Add(coroutine);
            return coroutine;
        }

        public void StopCoroutine(Coroutine coroutine)
        {
            if (coroutine == null) return;
            if (RootGameObject == null || !RootGameObject) return;
            (RootGameObject.GetComponent<CoroutineRunner>() ?? RootGameObject.AddComponent<CoroutineRunner>())
                .StopCoroutine(coroutine);
            _runningCoroutines.Remove(coroutine);
        }

        #endregion
        private class CoroutineRunner : MonoBehaviour { }
    }
}