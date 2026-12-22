using System;
using Unity.Cinemachine;
using UnityEngine;

public class ThirdPersonCameraController : MonoBehaviour
{

    
    [Header("Componentes")]
    [SerializeField] private GameInput gameInput;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform followTarget; 
    [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.44f, 0f);

    
    [Header("Camera Settings")]
    [SerializeField] [Range(0.1f,10f)] private float mouseLookSensitivity = 1;
    [SerializeField] [Range(0.1f,10f)] private float controllerLookSensitivity = 1;
    [SerializeField] [Range(0.01f,1f)]private float lookSmoothness = 0.05f;   
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;
    [SerializeField, ReadOnly] private float pitchInput = 0f;
    [SerializeField, ReadOnly] private float yawInput = 0f;

  
    [SerializeField] private bool enablePitch;
    [SerializeField] private bool enableYaw;

    [Header("Camera Status")]
    [SerializeField, ReadOnly] private float currentLookSensitivity;
    [SerializeField, ReadOnly] private float currentPitch;
    [SerializeField, ReadOnly] private float currentYaw;
    [SerializeField, ReadOnly] private float pitchVelocity;
    [SerializeField, ReadOnly] private float yawVelocity;


    private void Start()
    {
        currentPitch = pitchInput;
        currentYaw = yawInput;
    }

    private void LateUpdate()
    {
        FollowTarget(); 
        GetLookInput();
        HandleCameraLook();
    }


    private void FollowTarget()
    {
        
        cameraPivot.position = followTarget.position + pivotOffset;
        
    }
    
    
    private void GetLookInput()
    {

        if (gameInput.LookIsFromMouse)
        {
            currentLookSensitivity = mouseLookSensitivity;
        }
        else
        {
            currentLookSensitivity = controllerLookSensitivity * Time.deltaTime;
        }
        
        Vector2 lookInput = gameInput.LookInput * currentLookSensitivity;
        
        if (enablePitch)
        {
            pitchInput += lookInput.y;
            pitchInput = Mathf.Clamp(pitchInput, minPitch, maxPitch);
        }

        if (enableYaw)
        {
            yawInput += lookInput.x ;
        }
   
        
        
    }
    

    private void HandleCameraLook()
    {

   
        currentPitch = Mathf.SmoothDamp(currentPitch, pitchInput, ref pitchVelocity, lookSmoothness);
        currentYaw = Mathf.SmoothDamp(currentYaw, yawInput, ref yawVelocity, lookSmoothness);
     
        
        Quaternion lookRotation = Quaternion.Euler(currentPitch, currentYaw, 0);
        
            
        cameraPivot.rotation = lookRotation;

    }


    
    

}
