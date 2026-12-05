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
    [SerializeField, ReadOnly] private float pitchInput;
    [SerializeField, ReadOnly] private float yawInput;
    

    private void Update()
    {
        GetLookInput();
        HandleCameraLook();
    }

    private void LateUpdate()
    {
            
    }
    
    
    
    
    private void GetLookInput()
    {
        Vector2 lookInput = gameInput.LookInput;
        pitchInput += lookInput.y * lookSensitivity;
        pitchInput = Mathf.Clamp(pitchInput, minPitch, maxPitch);
        yawInput += lookInput.x * lookSensitivity;
        
        
    }
    

    private void HandleCameraLook()
    {
            
        cameraPivot.transform.localEulerAngles =  new Vector3(pitchInput, yawInput, 0f);
            
            
    }


    
    

}
