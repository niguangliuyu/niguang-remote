"""Register the signed MttVDD root device after copying the signed package.
Does not edit keys, firewall or other devices. Requires administrator rights.
"""
import argparse,ctypes as C,json,uuid
from ctypes import wintypes as W
from pathlib import Path
parser=argparse.ArgumentParser();parser.add_argument('--driver-directory',type=Path,required=True);args=parser.parse_args();dest=args.driver_directory.resolve()
if not (dest/'MttVDD.inf').is_file():raise SystemExit('MttVDD.inf not found')
if not C.windll.shell32.IsUserAnAdmin():raise SystemExit('Administrator required')
class GUID(C.Structure):
    _fields_ = [('data', C.c_ubyte * 16)]
class DEVICE(C.Structure):
    _fields_ = [('cbSize', W.DWORD), ('ClassGuid', GUID), ('DevInst', W.DWORD), ('Reserved', C.c_size_t)]
guid = GUID((C.c_ubyte * 16).from_buffer_copy(uuid.UUID('4d36e968-e325-11ce-bfc1-08002be10318').bytes_le))
api = C.WinDLL('setupapi', use_last_error=True)
newdev = C.WinDLL('newdev', use_last_error=True)
api.SetupDiCreateDeviceInfoList.argtypes = [C.POINTER(GUID), W.HWND]
api.SetupDiCreateDeviceInfoList.restype = W.HANDLE
api.SetupDiCreateDeviceInfoW.argtypes = [W.HANDLE,W.LPCWSTR,C.POINTER(GUID),W.LPCWSTR,W.HWND,W.DWORD,C.POINTER(DEVICE)]
api.SetupDiSetDeviceRegistryPropertyW.argtypes = [W.HANDLE,C.POINTER(DEVICE),W.DWORD,C.c_void_p,W.DWORD]
api.SetupDiCallClassInstaller.argtypes = [W.DWORD,W.HANDLE,C.POINTER(DEVICE)]
api.SetupDiGetDeviceInstanceIdW.argtypes = [W.HANDLE,C.POINTER(DEVICE),W.LPWSTR,W.DWORD,C.POINTER(W.DWORD)]
api.SetupDiDestroyDeviceInfoList.argtypes = [W.HANDLE]
newdev.UpdateDriverForPlugAndPlayDevicesW.argtypes = [W.HWND,W.LPCWSTR,W.LPCWSTR,W.DWORD,C.POINTER(W.BOOL)]
def check(result):
    if not result:
        raise C.WinError(C.get_last_error())
handle = api.SetupDiCreateDeviceInfoList(C.byref(guid), None)
if handle == C.c_void_p(-1).value:
    raise C.WinError(C.get_last_error())
registered = False
installed = False
info = DEVICE(); info.cbSize = C.sizeof(info)
try:
    check(api.SetupDiCreateDeviceInfoW(handle, 'MttVDD', C.byref(guid), 'iPad Remote Display', None, 1, C.byref(info)))
    hwid = C.create_unicode_buffer('Root\\MttVDD\0\0')
    check(api.SetupDiSetDeviceRegistryPropertyW(handle,C.byref(info),1,hwid,C.sizeof(hwid)))
    check(api.SetupDiCallClassInstaller(0x19,handle,C.byref(info)))
    registered = True
    reboot = W.BOOL()
    check(newdev.UpdateDriverForPlugAndPlayDevicesW(None,'Root\\MttVDD',str(dest/'MttVDD.inf'),0,C.byref(reboot)))
    installed = True
    instance = C.create_unicode_buffer(512)
    check(api.SetupDiGetDeviceInstanceIdW(handle,C.byref(info),instance,512,None))
    print(json.dumps({'status':'installed','instance_id':instance.value,'reboot_required':bool(reboot.value)}))
finally:
    if registered and not installed:
        api.SetupDiCallClassInstaller(0x5,handle,C.byref(info))
    api.SetupDiDestroyDeviceInfoList(handle)
