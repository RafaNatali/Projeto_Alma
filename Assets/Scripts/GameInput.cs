using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class GameInput : MonoBehaviour 
{

    public event EventHandler OnJumpAction;
    
    
    private PlayerInputActions playerInputActions;
    
    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }
    


    private void Awake()
    {
            playerInputActions = new PlayerInputActions();
            
    }
    
    private void OnEnable()
    {
        playerInputActions.Player.Enable();

        playerInputActions.Player.Move.started += OnMove;
        playerInputActions.Player.Move.performed += OnMove;
        playerInputActions.Player.Move.canceled += OnMove;
        
        playerInputActions.Player.Look.started += OnLook;
        playerInputActions.Player.Look.performed += OnLook;
        playerInputActions.Player.Look.canceled += OnLook;
        
        playerInputActions.Player.Jump.performed += OnJump;

    }

    private void OnDisable()
    {
        playerInputActions.Player.Disable();
        
        playerInputActions.Player.Move.started -= OnMove;
        playerInputActions.Player.Move.performed -= OnMove;
        playerInputActions.Player.Move.canceled -= OnMove;
        
        playerInputActions.Player.Look.started -= OnLook;
        playerInputActions.Player.Look.performed -= OnLook;
        playerInputActions.Player.Look.canceled -= OnLook;
        
        playerInputActions.Player.Jump.performed -= OnJump;
    }

    public void OnMove(InputAction.CallbackContext obj)
    {

        MoveInput = playerInputActions.Player.Move.ReadValue<Vector2>();
       

    }

    public void OnLook(InputAction.CallbackContext obj)
    {
        LookInput = playerInputActions.Player.Look.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext obj)
    {
        
        OnJumpAction?.Invoke(this, EventArgs.Empty);
        
        
    }
    
  
}