using System;
using UnityEngine;

public class ThirdPersonCameraController : MonoBehaviour
{
    [Header("Componentes")]
    [SerializeField] private GameInput gameInput;
    [SerializeField] private Transform cameraPivot;
    
    [Header("Camera Settings")]
    [SerializeField] [Range(0.1f,10f)] private float lookSensitivity = 1;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;
    [SerializeField, ReadOnly] private float pitchInput = 0f;
    [SerializeField, ReadOnly] private float yawInput = 0f;

    [SerializeField] private bool enablePitch;
    [SerializeField] private bool enableYaw;


    private void LateUpdate()
    {
        GetLookInput();
        HandleCameraLook();
    }
    
    
    
    
    
    private void GetLookInput()
    {
        Vector2 lookInput = gameInput.LookInput;
        
        if (enablePitch)
        {
            pitchInput += lookInput.y * lookSensitivity;
            pitchInput = Mathf.Clamp(pitchInput, minPitch, maxPitch);
        }

        if (enableYaw)
        {
            yawInput += lookInput.x * lookSensitivity;
        }
   
        
        
    }
    

    private void HandleCameraLook()
    {
            
        cameraPivot.transform.localEulerAngles =  new Vector3(pitchInput, yawInput, 0f);
            
            
    }


    
    

}
