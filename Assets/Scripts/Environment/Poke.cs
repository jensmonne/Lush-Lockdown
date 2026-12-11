using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class PokeCapFollower : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private XRBaseInteractable interactable;
    [SerializeField] private Transform cap;

    [Header("Feel")]
    [SerializeField] private float capTopOffset = 0.01f;
    [SerializeField] private float maxDepth = 0.04f;
    [SerializeField] private float returnSpeed = 0.3f;

    private Vector3 restLocal;
    private void Awake()
    {
       if (interactable == null) interactable = GetComponent<XRBaseInteractable>();
       if (cap == null) 
        {
            Debug.LogError("PokeCapFollower: assign the 'cap' child.", this);
            enabled =false;
            return;
        }
       restLocal = cap.localPosition;
    }
    private void OnDisable()
    {
        if (cap != null) cap.localPosition = restLocal;
    }
    private void Update()
    { float depth = GetPressDepth();
        Vector3 p = cap.localPosition;
        float targetY = cap.localPosition.y - depth;
        p.y = targetY < p.y ? p.y : Mathf.MoveTowards(p.y,targetY,returnSpeed * Time.deltaTime);
        p.x = restLocal.x;
        p.z = restLocal.z;
        cap.localPosition = p;
        
    }
    private float GetPressDepth() 
    {
        return 0f;
    }
}