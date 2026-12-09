using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

public class NovelAnimationManager
{
    private event Action AnimFinished;
    private Dictionary<AnimationKey, Animator> animatorData = new();
    private NovelAnimationExecuter animationExecuter = new();
    private readonly Func<bool> autoAdvancePredicate;

    public NovelAnimationManager(NovelAnimationObject[] objects, Func<bool> autoAdvancePredicate = null)
    {
        this.autoAdvancePredicate = autoAdvancePredicate;

        foreach(NovelAnimationObject anim in objects)
        {
            if(anim.TryGetAnimator(out Animator animator)) 
            {
                animatorData[anim.key] = animator;

            }
        }
    }

    public void Subscribe(Action action)
    {
        AnimFinished += action;
    }


    public Task PlayAnimation(NovelAnimationSettings anim, bool forceAutoAdvance = false)
    {
        if (anim == null)
        {
            Debug.LogWarning("PlayAnimation: NovelAnimationSettingsが未設定です。演出をスキップします。");
            return Task.CompletedTask;
        }

        return PlayAnimation(anim.animationKey, anim.animationClip, anim.preserveFinalState, forceAutoAdvance);
    }

    public async Task PlayAnimation(AnimationKey animationKey, AnimationClip animationClip, bool preserveFinalState, bool forceAutoAdvance = false)
    {
        if (animationKey == null || animationClip == null)
        {
            Debug.LogWarning("PlayAnimation: AnimationKeyまたはAnimationClipが未設定です。演出をスキップします。");
            return;
        }

        if (!animatorData.TryGetValue(animationKey, out Animator animator))
        {
            Debug.LogError($"Animatorが見つかりません: {animationKey}");
            return;
        }
        Debug.Log("ExecuteAnimation");
        Func<bool> predicate = forceAutoAdvance ? (() => true) : autoAdvancePredicate;
        await animationExecuter.ExecuteAsync(animator, animationClip, preserveFinalState, predicate);
        AnimFinished?.Invoke();
    }
}