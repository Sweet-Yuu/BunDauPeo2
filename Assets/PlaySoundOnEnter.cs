using UnityEngine;

public class PlaySoundOnEnter : StateMachineBehaviour
{
    public AudioClip soundClip;
    public bool stopOnExit = false;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        AudioSource source = animator.GetComponent<AudioSource>();
        if (source != null && soundClip != null)
        {
            source.clip = soundClip;
            source.Play();
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (stopOnExit)
        {
            AudioSource source = animator.GetComponent<AudioSource>();
            if (source != null) source.Stop();
        }
    }
}