using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class ButtonPerm : NetworkBehaviour
{
    [SerializeField]
    private ComponentController m_buttonNormal;
    [SerializeField]
    private ComponentController m_buttonDepressed;

    [SerializeField]
    private GameObject m_activatedObject;
    [SerializeField]
    private ButtonActivationType m_activationType;

    private NetworkVariable<bool> activated = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public override void OnNetworkSpawn()
    {
        activated.OnValueChanged += OnActivatedChanged;

        // Apply the current state for late-joining clients.
        ApplyButtonState(activated.Value);
    }

    public override void OnNetworkDespawn()
    {
        activated.OnValueChanged -= OnActivatedChanged;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || activated.Value)
            return;

        if (!other.CompareTag("Player"))
            return;

        activated.Value = true;
    }

    private void OnActivatedChanged(bool oldValue, bool newValue)
    {
        ApplyButtonState(newValue);
    }

    private void ApplyButtonState(bool isActivated)
    {
        

        if (m_buttonDepressed != null)
            m_buttonDepressed.SetEnabled(isActivated);

        if (m_buttonNormal != null)
            m_buttonNormal.SetEnabled(!isActivated);
        
        SetActivatedObject(isActivated);
    }

    private void SetActivatedObject(bool isActivated)
    {
        if (m_activatedObject == null)
            return;

        switch (m_activationType)
        {
            case ButtonActivationType.Animator:
                GameObject findButton = GameObject.FindWithTag("Toggle");
                ButtonToggle toggleButton = findButton == null
                    ? null
                    : findButton.GetComponent<ButtonToggle>();

                Animator animator = m_activatedObject.GetComponent<Animator>();

                if (animator != null)
                {
                    animator.SetBool("Button_down", isActivated);
                }
                
                if (toggleButton != null)
                {
                    // Prevent the normal button from changing the door state.
                    toggleButton.permActivated = isActivated; 

                    Debug.Log($"ButtonPerm: Setting permActivated to {isActivated} on ButtonToggle.");
                }
                break; 

            case ButtonActivationType.Path:
                
                PathFlicker pathFlicker = m_activatedObject.GetComponent<PathFlicker>();
                if (pathFlicker != null)
                {
                    if (isActivated)
                    {
                        pathFlicker.BeginFlickering();
                    }
                    
                }
                break;
        }
    }
}