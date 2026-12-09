/**
 * Copyright (c) 2017 The Campfire Union Inc - All Rights Reserved.
 *
 * Licensed under the MIT license. See LICENSE file in the project root for
 * full license information.
 *
 * Email:   info@campfireunion.com
 * Website: https://www.campfireunion.com
 */

using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;

namespace VRKeys {

	/// <summary>
	/// Base class for platform-specific inputs and controller access.
	/// </summary>
	public class Controller : MonoBehaviour {
		private Mallet mallet;
		private InputDeviceCharacteristics caracteristicas;
		private readonly List<InputDevice> dispositivos = new List<InputDevice> ();
		private InputDevice _device = new InputDevice ();

		private void Start () {
			mallet = GetComponent<Mallet> ();

			caracteristicas = InputDeviceCharacteristics.Controller |
				((mallet.hand == Mallet.MalletHand.Left) ? InputDeviceCharacteristics.Left : InputDeviceCharacteristics.Right);
		}

		private InputDevice GetDevice () {
			if (_device.isValid) return _device;
			if (caracteristicas == InputDeviceCharacteristics.None) return _device;

			InputDevices.GetDevicesWithCharacteristics (caracteristicas, dispositivos);
			foreach (InputDevice dispositivo in dispositivos) {
				if (!dispositivo.isValid) continue;
				_device = dispositivo;
				break;
			}

			return _device;
		}

		private bool DeviceIsValid () {
			return GetDevice ().isValid;
		}

		public void TriggerPulse () {
			if (!DeviceIsValid ()) return;

			GetDevice ().SendHapticImpulse (0, 0.3f, 0.05f);
		}

		public bool OnGrip () {
			if (!DeviceIsValid ()) return false;

			bool value;
			GetDevice ().TryGetFeatureValue (CommonUsages.gripButton, out value);
			return value;
		}
	}
}