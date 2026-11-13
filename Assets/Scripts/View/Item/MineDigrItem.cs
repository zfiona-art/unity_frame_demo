using Cysharp.Threading.Tasks;
using DG.Tweening;
using FrameWork.Sound;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using YooAsset;

public class MineDigrItem : MonoBehaviour
{
    [SerializeField] private SkeletonGraphic spine;
    [SerializeField] private RectTransform roleRoot;
    [SerializeField] private RectTransform rectCoin;

    private string _currentSpineLocation;
    private Vector3 _roleRootBaseScale = Vector3.one;
    private YooAssetHandleOwner _handleOwner;
    private float _attackDuration;
    private Graphic _coinGraphic;
    private Vector2 _coinBasePosition;
    
    private Tween _coinHideTween;

    private void Awake()
    {
        _roleRootBaseScale = roleRoot != null ? roleRoot.localScale : Vector3.one;
        _coinBasePosition = rectCoin != null ? rectCoin.anchoredPosition : Vector2.zero;
        _coinGraphic = rectCoin != null ? rectCoin.GetComponent<Graphic>() : null;
    }

    public async UniTask PlayMineAsync(int minerId, bool faceLeft)
    {
        if (_handleOwner == null)
            _handleOwner = YooAssetHandleOwner.GetOrAdd(gameObject);
        SetFacing(faceLeft);

        if (spine == null)
        {
            return;
        }

        var spineLocation = $"Spine_role{minerId}";
        if (_currentSpineLocation != spineLocation)
        {
            if (spine.AnimationState != null) spine.AnimationState.Complete -= OnAttackAnimComplete;
            spine.enabled = false;
            _attackDuration = 0f;
            var handle = YooAssets.LoadAssetAsync<SkeletonDataAsset>(spineLocation);
            _handleOwner.SetHandle("spine_role", handle);
            await handle.ToUniTask();

            if (this == null || spine == null)
            {
                return;
            }

            var targetAsset = handle.GetAssetObject<SkeletonDataAsset>();
            spine.skeletonDataAsset = targetAsset;
            spine.Initialize(true);
            _currentSpineLocation = spineLocation;
        }

        if (spine.AnimationState == null)
        {
            spine.Initialize(true);
        }

        spine.enabled = true;

        // Cache attack animation duration for coin fly timing
        if (_attackDuration <= 0f && spine.SkeletonData != null)
        {
            var attackAnim = spine.SkeletonData.FindAnimation("attack");
            if (attackAnim != null)
            {
                _attackDuration = attackAnim.Duration;
            }
        }

        spine.AnimationState.Complete -= OnAttackAnimComplete;
        spine.AnimationState.Complete += OnAttackAnimComplete;

        spine.AnimationState.SetAnimation(0, "attack", true);
    }

    private void OnAttackAnimComplete(TrackEntry trackEntry)
    {
        if (!isActiveAndEnabled || trackEntry.Animation.Name != "attack")
        {
            return;
        }

        SoundManager.Instance.PlayMiningSound().Forget();
        PlayCoinFlyEffect();
    }

    private void PlayCoinFlyEffect()
    {
        if (rectCoin == null)
        {
            return;
        }

        rectCoin.DOKill();
        rectCoin.anchoredPosition = _coinBasePosition;
        rectCoin.gameObject.SetActive(true);
        if (_coinGraphic != null)
        {
            _coinGraphic.color = new Color(_coinGraphic.color.r, _coinGraphic.color.g, _coinGraphic.color.b, 1f);
        }

        var animDuration = _attackDuration > 0f ? _attackDuration * 0.8f : 0.4f;
        var randomOffsetX = Random.Range(-20f, 20f);
        var targetX = _coinBasePosition.x + randomOffsetX;
        var targetY = _coinBasePosition.y + 80f;

        rectCoin.DOAnchorPos(new Vector2(targetX, targetY), animDuration).SetEase(Ease.OutQuad);

        if (_coinGraphic != null)
        {
            _coinGraphic.DOFade(0f, animDuration).SetEase(Ease.InQuad);
        }

        _coinHideTween?.Kill();
        _coinHideTween = DOVirtual.DelayedCall(animDuration, () =>
        {
            if (rectCoin != null) rectCoin.gameObject.SetActive(false);
        }).SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    private void SetFacing(bool faceLeft)
    {
        if (roleRoot == null)
        {
            return;
        }

        var scale = _roleRootBaseScale;
        scale.x = Mathf.Abs(scale.x) * (faceLeft ? -1f : 1f);
        roleRoot.localScale = scale;
    }

    private void OnDisable()
    {
        _coinHideTween?.Kill();
        if (rectCoin != null) rectCoin.DOKill();
        if (_coinGraphic != null) _coinGraphic.DOKill();
    }

    private void OnDestroy()
    {
        if (spine != null && spine.AnimationState != null)
        {
            spine.AnimationState.Complete -= OnAttackAnimComplete;
        }

        if (rectCoin != null)
        {
            rectCoin.DOKill();
        }
    }
}
