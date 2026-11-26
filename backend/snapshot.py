"""Headless battery reader, using pinned HaloBattery providers (MIT).
Stdout: JSON lines. Parent enforces a 30-second process deadline.
"""
from __future__ import annotations
import hashlib
import importlib
import inspect
import json
import logging
import sys
import time
from dataclasses import asdict

MODULES = (
    'ajazz alienware am_infinity areson arbiter astro asus atk_nearlink '
    'attackshark_r11 attackshark_r5 audeze barracuda barracuda_x blackshark_mtk '
    'blackshark_v3x coolermaster corsair dareu darmoshark endgame_we endgame_4k '
    'eweadn eweadn_ydx fantech finalmouse fractal glorious gwolves hyperx '
    'hyperx_alpha2 hyperx_alpha_wireless hyperx_cloud3 hyperx_cloud3s '
    'hyperx_cloud_core hyperx_cloud_flight hyperx_ngenuity inphic io_aurora '
    'irocks jabra jbl jbl_hidv3 jbl_quantum350 keychron kraken_v4 lamzu '
    'lamzu_sw logitech logitech_centurion logitech_g325 machenike mchose '
    'mchose_v9 moondrop msi ninjutso_sprime ninjutso_sora_v3 nzxt plantronics '
    'pulsar rapoo razer redsquare royuan skullcandy sony_inzone sony_h9ii '
    'steelseries steelseries_elite turtlebeach urx vaxee wlmouse wraith zowie'
).split()
HEADSET_MODULES = set(('astro audeze barracuda barracuda_x blackshark_mtk blackshark_v3x '
    'fractal hyperx hyperx_alpha2 hyperx_alpha_wireless hyperx_cloud3 hyperx_cloud3s '
    'hyperx_cloud_core hyperx_cloud_flight hyperx_ngenuity jabra jbl jbl_hidv3 '
    'jbl_quantum350 kraken_v4 logitech_centurion logitech_g325 moondrop nzxt '
    'plantronics skullcandy sony_inzone sony_h9ii steelseries_elite turtlebeach urx').split())
MIXED_MODULES = {'razer', 'logitech', 'steelseries', 'asus', 'corsair', 'royuan', 'machenike', 'mchose'}

def emit(value):
    print(json.dumps(value, ensure_ascii=True, separators=(',', ':')), flush=True)

def normalize(value, fallback_kind=''):
    """Keep unknown, stale and charging-only placeholders distinct from real levels."""
    data = asdict(value)
    kind = data.get('kind') or fallback_kind
    if kind not in ('mouse', 'headset'):
        return None
    level = data.get('level')
    valid = (type(level) is int and 0 <= level <= 100 and data.get('online', True)
             and not data.get('polling_stale', False))
    approx = data.get('approx', '')
    if approx and not approx.startswith('about '):
        valid = False
    return dict(type='device', key=hashlib.sha256(data['key'].encode()).hexdigest()[:24],
                name=data['name'], kind=kind, level=level if valid else -1,
                charging=bool(data.get('charging')) if valid else False,
                approximate=bool(approx), source=data.get('source', ''),
                online=bool(data.get('online', True)))

def providers():
    from providers.base import Provider
    for module in MODULES:
        try:
            imported = importlib.import_module('providers.' + module)
            for _, cls in inspect.getmembers(imported, inspect.isclass):
                if cls.__module__ == imported.__name__ and cls is not Provider and issubclass(cls, Provider):
                    yield module, cls
        except Exception as error:
            emit(dict(type='error', provider=module, error=type(error).__name__))

def run():
    import hid
    logging.disable(logging.CRITICAL)
    # Native, audio-gated reader exclusively owns the disruptive G435 bridge.
    original_enumerate = hid.enumerate
    def safe_enumerate(*args, **kwargs):
        return [d for d in original_enumerate(*args, **kwargs)
                if (d.get('vendor_id'), d.get('product_id')) not in
                {(0x046d,0x0acb),(0x1d57,0xfa60),(0x1d57,0xfa65)}]
    hid.enumerate = safe_enumerate
    started = time.monotonic()
    count = 0
    try:
        from providers.bluetooth_native import one_shot_snapshot
        from providers.bluetooth import group_devices
        for status in group_devices(one_shot_snapshot(), []):
            row = normalize(status)
            if row:
                emit(row); count += 1
    except Exception as error:
        emit(dict(type='error', provider='bluetooth', error=type(error).__name__))
    for module, cls in providers():
        if time.monotonic() - started > 24:
            emit(dict(type='error', provider=module, error='Deadline'))
            break
        try:
            for status in cls().poll():
                fallback = 'headset' if module in HEADSET_MODULES else '' if module in MIXED_MODULES else 'mouse'
                row = normalize(status, fallback)
                if row:
                    emit(row); count += 1
        except Exception as error:
            emit(dict(type='error', provider=module, error=type(error).__name__))
    if time.monotonic()-started<24:
        try:
            from generic_hid import poll
            for status in poll():
                row=normalize(status)
                if row:emit(row);count+=1
        except Exception as error:
            emit(dict(type='error',provider='standard HID',error=type(error).__name__))
    emit(dict(type='complete', devices=count, seconds=round(time.monotonic()-started, 3)))

if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    run()
