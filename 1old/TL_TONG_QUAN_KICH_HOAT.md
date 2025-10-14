# Activation System Flow

## Overview
The application implements a comprehensive activation system that manages device registration, trial periods, and license verification. This document outlines the activation flow based on the implementation in `main.py`.

## Activation Flow

1. **Application Initialization**
   - Device ID is generated on first run via `get_device_id()`
   - Config file created with default values including `device_id` and `first_run: true`
   - Internet connection is verified before proceeding

2. **Tab Management**
   - All tabs are initially locked until activation status is confirmed
   - Only the activation tab is accessible if the device is not activated

3. **Activation Status Check**
   - `check_activation()` method verifies the current activation status
   - If internet connection is unavailable, an error dialog is shown

4. **Activation Scenarios**

   a. **Already Activated Device:**
      - All tabs are enabled
      - Application functions normally

   b. **New Device (Unregistered):**
      - System identifies requirement for registration via `activation_status.require_registration`
      - User is redirected to activation tab
      - Registration dialog is shown to collect user information

   c. **Trial Period:**
      - For unactivated devices, trial period status is checked
      - If trial is still valid, all tabs are enabled with remaining days shown
      - If trial has expired, user is redirected to activation tab

5. **User Registration Process**
   - `show_registration_dialog()` collects user information
   - On successful registration, `on_registration_completed()` handles the response
   - User data is saved and activation status updated

6. **Activation State Changes**
   - `on_activation_changed()` responds to activation state changes
   - When activated, all tabs are enabled and config is updated

7. **Session Management**
   - `save_data_before_exit()` updates last usage time for trial users
   - Trial usage is tracked between sessions

8. **Background Processes**
   - Timer-based checks may verify activation status periodically
   - All timers are properly stopped during application closure

## Key Components

- **Device Identification**: Unique device ID generation and persistence
- **Trial Management**: Tracking of trial period start, usage, and expiration
- **User Registration**: Collection and verification of user information
- **UI Control**: Dynamic enabling/disabling of application features based on activation status
- **Session Tracking**: Monitoring of usage time for trial periods 