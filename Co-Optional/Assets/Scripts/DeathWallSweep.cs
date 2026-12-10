using Unity.Netcode;
using UnityEngine;

public class DeathWallSweep : NetworkBehaviour
{
    private readonly NetworkVariable<Vector3> m_stopPosition = new();
    private readonly NetworkVariable<float> m_speed = new();
    private readonly NetworkVariable<bool> m_isMoving = new();

    public void InitializeServer(Vector3 stopPosition, float speed)
    {
        if (!IsServer)
            return;

        m_stopPosition.Value = stopPosition;
        m_speed.Value = speed;
        m_isMoving.Value = true;
    }

    private void Update()
    {
        if (!IsServer || !m_isMoving.Value)
            return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            m_stopPosition.Value,
            m_speed.Value * Time.deltaTime
        );

        if (Vector3.Distance(
                transform.position,
                m_stopPosition.Value) <= 0.01f)
        {
            transform.position = m_stopPosition.Value;
            m_isMoving.Value = false;
        }
    }
}
