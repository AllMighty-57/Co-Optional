using UnityEngine;

public class StartAnimation : MonoBehaviour
{
    private Animator animator;
    void Start()
    {
        animator = GetComponent<Animator>(); 

        animator.SetBool("Button_down", true);
    }
        
}
