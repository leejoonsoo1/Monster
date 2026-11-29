using System;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    // EntityComponent가 생성하고 관리하는 전투 포켓몬입니다.
    public class BattlePokemon : EntityLogic
    {
        private const float mAttackDuration = 0.42f;
        private const float mMaxAttackDistance = 0.65f;

        private SpriteRenderer mSpriteRenderer;
        private Animator mSpriteAnimator;
        private Sprite mDefaultSprite;
        private float mIdleAnimatorSpeed = 1f;

        private BattlePokemon mAttackTarget;
        private Vector3 mAttackStartPosition;
        private Vector3 mAttackOffset;
        private float mAttackElapsedSeconds;
        private Action mAttackImpact;

        public BattlePokemonData PokemonData { get; private set; }
        internal bool IsAttackPlaying { get; private set; }

        protected internal override void OnInit(object userData)
        {
            base.OnInit(userData);

            mSpriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (mSpriteRenderer != null)
            {
                mDefaultSprite = mSpriteRenderer.sprite;
                mSpriteAnimator = mSpriteRenderer.GetComponent<Animator>();

                if (mSpriteAnimator != null)
                {
                    mIdleAnimatorSpeed = mSpriteAnimator.speed;
                }
            }
        }

        protected internal override void OnShow(object userData)
        {
            base.OnShow(userData);

            PokemonData = userData as BattlePokemonData;
            if (PokemonData == null)
            {
                Log.Error("BattlePokemonData가 유효하지 않습니다.");
                return;
            }

            Name = Entity.EntityAssetName;
            transform.SetPositionAndRotation(PokemonData.Position, PokemonData.Rotation);
            transform.localScale = Vector3.one * PokemonData.Scale;

            if (mSpriteRenderer == null)
            {
                Log.Error("BattlePokemon의 SpriteRenderer를 찾을 수 없습니다.");
                return;
            }

            // 직접 지정한 Sprite가 있으면 애니메이션이 덮어쓰지 않도록 합니다.
            Sprite overrideSprite = PokemonData.PokemonSprite;
            if (mSpriteAnimator != null)
            {
                mSpriteAnimator.enabled = overrideSprite == null;
                mSpriteAnimator.speed = mIdleAnimatorSpeed;
            }

            if (overrideSprite != null)
            {
                mSpriteRenderer.sprite = overrideSprite;
            }
            else
            {
                mSpriteRenderer.sprite = mDefaultSprite;
            }
            mSpriteRenderer.enabled = true;
        }

        // 공격하는 포켓몬만 상대 쪽으로 움직이고, 상대의 대기 애니메이션은 잠시 멈춥니다.
        internal void PlayAttack(BattlePokemon target, Action onImpact)
        {
            EndAttack();

            mAttackTarget = target;
            mAttackStartPosition = transform.position;
            mAttackOffset = Vector3.ClampMagnitude((target.transform.position - mAttackStartPosition) * 0.2f, mMaxAttackDistance);
            mAttackElapsedSeconds = 0f;
            mAttackImpact = onImpact;
            IsAttackPlaying = true;

            target.SetIdleAnimationPaused(true);
        }

        protected internal override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (IsAttackPlaying != true)
            {
                return;
            }

            if (mAttackTarget == null || mAttackTarget.PokemonData == null)
            {
                EndAttack();
                return;
            }

            mAttackElapsedSeconds += realElapseSeconds;
            float progress = Mathf.Clamp01(mAttackElapsedSeconds / mAttackDuration);
            transform.position = mAttackStartPosition + mAttackOffset * Mathf.Sin(progress * Mathf.PI);

            // 상대에게 가장 가까워지는 순간에 피해를 한 번만 처리합니다.
            if (progress >= 0.5f && mAttackImpact != null)
            {
                Action impact = mAttackImpact;
                mAttackImpact = null;
                impact();
            }

            if (progress >= 1f)
            {
                EndAttack();
            }
        }

        // 공격이 끝나거나 엔티티가 회수되면 위치와 대기 애니메이션을 복원합니다.
        private void EndAttack()
        {
            if (IsAttackPlaying != true)
            {
                return;
            }

            transform.position = mAttackStartPosition;
            if (mAttackTarget != null)
            {
                mAttackTarget.SetIdleAnimationPaused(false);
            }

            mAttackTarget = null;
            mAttackImpact = null;
            IsAttackPlaying = false;
        }

        private void SetIdleAnimationPaused(bool isPaused)
        {
            if (mSpriteAnimator == null)
            {
                return;
            }

            if (isPaused)
            {
                mSpriteAnimator.speed = 0f;
            }
            else
            {
                mSpriteAnimator.speed = mIdleAnimatorSpeed;
            }
        }

        protected internal override void OnHide(bool isShutdown, object userData)
        {
            EndAttack();
            PokemonData = null;
            base.OnHide(isShutdown, userData);
        }
    }
}
