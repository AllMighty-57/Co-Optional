using System;
using UnityEngine;

public class FallenOff : MonoBehaviour
{
    [SerializeField]
    private GameObject m_object;
    private Rigidbody m_objectRb;
    
    [SerializeField]
    private bool PlayerHead;

    public bool HasFallen;
    public event Action OnFellStateChanged;
    public event Action OnHeadFellStateChanged;

    private void Start()
    {
        m_objectRb = m_object.GetComponent<Rigidbody>(); 
        if (CompareTag("Player"))
        {
            PlayerHead = true;
        }
    }

    private void Update()
    {
        if (m_object.transform.position.y <= -35)
        {
            HasFallen = true;
            if (PlayerHead)
            {
                OnHeadFellStateChanged?.Invoke();
            }
            else 
            {
                OnFellStateChanged?.Invoke();
            }
            
        }
    }
}
