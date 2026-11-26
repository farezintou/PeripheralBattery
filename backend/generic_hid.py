"""Read standard HID Battery Strength / Relative State of Charge feature fields.
Never sends vendor commands or opens a mouse motion stream. Descriptor reads are
cached by Windows; unsupported devices are skipped.
"""
import ctypes as c
from ctypes import wintypes as w
from providers.base import DeviceStatus
from providers.hidlist import interface_paths

class Caps(c.Structure):
    _fields_=[('usage',w.USHORT),('page',w.USHORT),('input',w.USHORT),
              ('output',w.USHORT),('feature',w.USHORT),('reserved',w.USHORT*17),
              ('counts',w.USHORT*10)]

class ValueCaps(c.Structure):
    _fields_=[('page',w.USHORT),('report',w.BYTE),('alias',w.BYTE),
              ('bitfield',w.USHORT),('collection',w.USHORT),('linkusage',w.USHORT),
              ('linkpage',w.USHORT),('isrange',w.BYTE),('strings',w.BYTE),
              ('designators',w.BYTE),('absolute',w.BYTE),('null',w.BYTE),
              ('reserved',w.BYTE),('bits',w.USHORT),('count',w.USHORT),
              ('reserved2',w.USHORT*5),('unitexp',w.ULONG),('units',w.ULONG),
              ('minimum',w.LONG),('maximum',w.LONG),('physmin',w.LONG),
              ('physmax',w.LONG),('usage',w.USHORT),('usagemax',w.USHORT),
              ('rest',w.USHORT*6)]

def percent(value,minimum,maximum):
    if maximum<=minimum or not minimum<=value<=maximum:return None
    return round(100*(value-minimum)/(maximum-minimum))

def poll():
    k=c.WinDLL('kernel32',use_last_error=True);h=c.WinDLL('hid')
    k.CreateFileW.argtypes=[w.LPCWSTR,w.DWORD,w.DWORD,c.c_void_p,w.DWORD,w.DWORD,c.c_void_p];k.CreateFileW.restype=w.HANDLE
    k.CloseHandle.argtypes=[w.HANDLE]
    h.HidD_GetPreparsedData.argtypes=[w.HANDLE,c.POINTER(c.c_void_p)]
    h.HidD_FreePreparsedData.argtypes=[c.c_void_p]
    h.HidP_GetCaps.argtypes=[c.c_void_p,c.POINTER(Caps)]
    h.HidP_GetValueCaps.argtypes=[c.c_int,c.POINTER(ValueCaps),c.POINTER(w.USHORT),c.c_void_p]
    h.HidP_GetUsageValue.argtypes=[c.c_int,w.USHORT,w.USHORT,w.USHORT,c.POINTER(w.ULONG),c.c_void_p,c.c_void_p,w.ULONG]
    h.HidD_GetFeature.argtypes=[w.HANDLE,c.c_void_p,w.ULONG]
    h.HidD_GetProductString.argtypes=[w.HANDLE,c.c_void_p,w.ULONG]
    result=[]
    for path in interface_paths() or ():
        handle=k.CreateFileW(path,0,3,None,3,0,None)
        if handle in (None,c.c_void_p(-1).value):continue
        pp=c.c_void_p()
        try:
            if not h.HidD_GetPreparsedData(handle,c.byref(pp)):continue
            caps=Caps()
            if h.HidP_GetCaps(pp,c.byref(caps))!=0x110000 or not 0<caps.feature<=4096:continue
            count=w.USHORT(caps.counts[8]) # NumberFeatureValueCaps
            if not 0<count.value<256:continue
            values=(ValueCaps*count.value)()
            if h.HidP_GetValueCaps(2,values,c.byref(count),pp)!=0x110000:continue
            for value in values[:count.value]:
                usage=value.usage
                if not ((value.page==6 and usage==0x20) or (value.page==0x85 and usage in (0x64,0x65))):continue
                if value.isrange and value.usagemax!=usage:continue
                if value.minimum!=0 or value.maximum not in (100,255):continue
                report=c.create_string_buffer(caps.feature);report[0]=bytes([value.report])
                if not h.HidD_GetFeature(handle,report,len(report)):continue
                raw=w.ULONG()
                if h.HidP_GetUsageValue(2,value.page,value.collection,usage,c.byref(raw),pp,report,len(report))!=0x110000:continue
                level=percent(raw.value,value.minimum,value.maximum)
                if level is None:continue
                name=c.create_unicode_buffer(256)
                h.HidD_GetProductString(handle,name,c.sizeof(name))
                low=name.value.lower()
                kind='mouse' if (caps.page==1 and caps.usage==2) or 'mouse' in low else 'headset' if any(x in low for x in ('headset','headphone','buds','науш')) else ''
                if not kind:continue
                result.append(DeviceStatus('hid:'+path,name.value or 'HID device',level,source='standard HID',kind=kind))
                break
        finally:
            if pp.value:h.HidD_FreePreparsedData(pp)
            k.CloseHandle(handle)
    return result
