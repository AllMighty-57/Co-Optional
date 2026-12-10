using UnityEngine;

public class ShutBehind : MonoBehaviour
{
    [SerializeField]
    private Animator m_animator;

    private void OnTriggerEnter(Collider other)
    { 
        if (other.CompareTag("Player"))
            m_animator.SetBool("Button_down", false);
    }
}
