using System;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private PlayerInput m_playerInput;
    [SerializeField] private AgentMover m_agentMover;

    [SerializeField] 
    private InteractionDetector m_interactionDetector;
    [SerializeField] 
    private Animator m_animator;
    [SerializeField] 
    private AnimationEvents m_animationEvents;

    private bool m_isInteracting, m_isChopping;
    
    [SerializeField]
    private GameObject m_axeModel, m_pickaxeModel, m_playerHead, m_crateModel;

    [SerializeField] 
    private FallenOff m_fallenOff;
    [SerializeField] 
    private CameraFollow m_cameraFollow;
    [SerializeField] 
    private GameObject m_playerBodyVisual;
    

    private NetworkVariable<bool> m_isDead = new(false);

    public bool IsDead => m_isDead.Value;


    private NetworkVariable<ulong> m_heldNetworkObjectId = new(ulong.MaxValue);
    private NetworkVariable<ObjectType> m_heldObjectType = new(ObjectType.None);


    private void OnEnable()
    {
        m_playerInput.OnPickupPressed += HandlePickUpPressed;
        m_playerInput.OnInteractPressed += HandleActionPressed;
        m_playerInput.OnDropPressed += HandleDropPressed;
    }

    private void HandleDropPressed()
    {
        if (m_isInteracting || m_isChopping)
            return;
        if(m_heldObjectType.Value == ObjectType.None) 
            return;

        RequestDropCurrentItemServerRpc();

    }

    [Rpc(SendTo.Server)]
    private void RequestDropCurrentItemServerRpc()
    {
        DropCurrentItem();
    }

    private void HandlePickUpPressed()
    {
        if(m_isInteracting || m_isChopping)
            return; 
        if(m_interactionDetector.ClosestInteractable == null)
            return; 

        m_animator.SetBool("Interact", true);
        m_isInteracting = true;
    }
    private void OnDisable()
    {
        m_playerInput.OnPickupPressed -= HandlePickUpPressed;
        m_playerInput.OnInteractPressed -= HandleActionPressed;
        m_playerInput.OnDropPressed -= HandleDropPressed;
    }

    private void HandleActionPressed()
    {
        if(!IsOwner)
            return; 
        if(m_isChopping || m_isInteracting)
            return; 
        if(m_heldObjectType.Value is ObjectType.Axe or ObjectType.PickAxe)
        {
            m_isChopping = true;
            m_animator.SetTrigger("Chop");
        }
    }

    override public void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        m_interactionDetector.Initialize(IsOwner);

        m_heldObjectType.OnValueChanged += HandleHeldItemChanged;
        m_isDead.OnValueChanged += HandleDeathStateChanged;
        
        if (IsServer && m_fallenOff != null)
            m_fallenOff.OnFallen += HandlePlayerDeath;

        HandleItemOnJoin();
        HandleDeathStateChanged(false, m_isDead.Value);

        if (IsOwner)
        {
            m_animationEvents.OnInteract += HandleInteractAction;
            m_animationEvents.OnAnimationDone += HandleAnimationDone;

            string playerName =
            PlayerPrefs.GetString("PlayerName", $"Player {OwnerClientId + 1}");

            SubmitPlayerNameRpc(playerName);
        }
    }

    [Rpc(SendTo.Server)]
    private void SubmitPlayerNameRpc(string playerName)
    {
        if (CoopRunTracker.Instance == null)
            return;

        CoopRunTracker.Instance.RegisterPlayer(
            OwnerClientId,
            playerName);
    }

    private void HandlePlayerDeath()
    {
        if (!IsServer || m_isDead.Value)
            return;
        
        DropCurrentItem();

        m_isDead.Value = true;

        GameManager gameManager =
            FindFirstObjectByType<GameManager>();

        if (gameManager != null)
        {
            gameManager.RegisterPlayerDeath(OwnerClientId);
            gameManager.SpawnHead();
        }

        TriggerDeathCameraShakeClientRpc(OwnerClientId);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || m_isDead.Value)
            return;

        bool enteredDeathObject =
            other.CompareTag("Death") ||
            other.transform.root.CompareTag("Death");

        if (enteredDeathObject)
        {
            HandlePlayerDeath();
        }
    }

    [Rpc(SendTo.Everyone)]
    private void TriggerDeathCameraShakeClientRpc(ulong deadClientId)
    {
        ulong localClientId =
            NetworkManager.Singleton.LocalClientId;

        // Do not shake the camera of the player who died.
        if (localClientId == deadClientId)
            return;

        NetworkObject localPlayer =
            NetworkManager.Singleton.LocalClient.PlayerObject;

        if (localPlayer == null)
            return;

        CameraFollow localCamera =
            localPlayer.GetComponent<CameraFollow>();

        if (localCamera != null)
            localCamera.ShakeCamera();
    }

    private void HandleDeathStateChanged(bool previousValue, bool isDead)
    {
        if (m_playerBodyVisual != null)
            m_playerBodyVisual.SetActive(!isDead);

        if (m_agentMover != null)
            m_agentMover.enabled = !isDead;

        if (m_interactionDetector != null)
            m_interactionDetector.enabled = !isDead;

        if (isDead && IsOwner)
        {
            PlayerController spectatorTarget = FindLivingPlayer();

            if (spectatorTarget != null && m_cameraFollow != null)
                m_cameraFollow.BeginSpectating(spectatorTarget.transform);
        }
    }

    private PlayerController FindLivingPlayer()
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                continue;

            PlayerController player =
                client.PlayerObject.GetComponent<PlayerController>();

            if (player != null && player != this && !player.IsDead)
                return player;
        }

        return null;
    }


    private void HandleItemOnJoin()
    {
        if(m_heldObjectType.Value != ObjectType.None)
        {
            HandleHeldItemChanged(ObjectType.None, m_heldObjectType.Value);
        }
    }

    private void HandleHeldItemChanged(ObjectType previousValue, ObjectType newValue)
    {
        m_axeModel.SetActive(newValue == ObjectType.Axe);
        m_pickaxeModel.SetActive(newValue == ObjectType.PickAxe); 
        m_playerHead.SetActive(newValue == ObjectType.PlayerHead);
        m_crateModel.SetActive(newValue == ObjectType.Crate);
    }

    private void HandleAnimationDone()
    {
        m_isInteracting = false;
        m_isChopping = false;
    }

    private void HandleInteractAction()
    {
        if(m_interactionDetector.ClosestInteractable is PickableBase)
        {
            RequestPickUpServerRpc(
                m_interactionDetector.ClosestInteractable.NetworkObject.NetworkObjectId);
        }
    }


    [Rpc(SendTo.Server)]
    private void RequestPickUpServerRpc(ulong networkObjectId)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects
            .TryGetValue(networkObjectId, out NetworkObject target))
        {
            return;
        }
        if (!target.TryGetComponent(out PickableBase pickableItem))
        {
            return;
        }
        if (!pickableItem.CanBePickedUp)
        {
            return;
        }
        if (m_heldObjectType.Value != ObjectType.None)
        {
            DropCurrentItem();
        }
        if (pickableItem is PickableTool)
        {
            m_heldNetworkObjectId.Value = networkObjectId;
        }


        m_heldObjectType.Value = pickableItem.ObjectType;
        pickableItem.PickUp();
    }
    private void DropCurrentItem()
    {
        if (!IsServer)
            return;

        if (m_heldObjectType.Value == ObjectType.None)
        {
            m_heldNetworkObjectId.Value = ulong.MaxValue;
            return;
        }

        if (m_heldObjectType.Value is ObjectType.Axe or ObjectType.PickAxe 
                or ObjectType.Crate or ObjectType.PlayerHead)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(
                m_heldNetworkObjectId.Value, out NetworkObject target))
            {
                if (target.TryGetComponent(out PickableTool pickableItem))
                {
                    float dropDistance = 1.5f;

                    Vector3 dropPosition =
                        transform.position + transform.forward * dropDistance;

                    pickableItem.Drop(dropPosition);
                }
            }
        }

            m_heldObjectType.Value = ObjectType.None;
        m_heldNetworkObjectId.Value = ulong.MaxValue;
    }

    public override void OnNetworkDespawn()
    {
        m_heldObjectType.OnValueChanged -= HandleHeldItemChanged;
        m_isDead.OnValueChanged -= HandleDeathStateChanged;

        if (IsServer && m_fallenOff != null)
            m_fallenOff.OnFallen -= HandlePlayerDeath;

        if (IsServer)
            DropCurrentItem();

        if (IsOwner)
        {
            m_animationEvents.OnInteract -= HandleInteractAction;
            m_animationEvents.OnAnimationDone -= HandleAnimationDone;
        }

        base.OnNetworkDespawn();
    }
    

    void Update()
    {
        if (!IsOwner || m_isDead.Value)
            return; 
        
        Vector2 moveInput = m_playerInput.MoveInput;
        if(m_isChopping || m_isInteracting)
        {
            moveInput = Vector2.zero;
        }
        m_agentMover.Move(moveInput);
    }
}
