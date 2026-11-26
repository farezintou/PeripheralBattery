"""Generate a precise provider inventory; this is not a hardware certification list."""
import ast
import pathlib
import sys
root=pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'backend'))
from snapshot import MODULES
lines=['# Compatibility inventory','',
       '**Implemented protocol coverage; untested hardware is not certified.**','',
       'Local hardware verification: `1D57:FA60` mouse battery reports work (model 0x10 uses',
       '10-percent steps). G435 `046D:0ACB` returned 3723 mV, approximately 39%; the live',
       'Core Audio meter and quiet gate also work.',
       'Bluetooth, standard HID and the other USB models need community hardware testing.','',
       '## Native and standard readers','',
       '- Xenta/Attack Shark `1D57` passive `03 MM 40 ST NN` mouse reports.',
       '- Logitech G435 `046D:0ACB`, audio-gated USB bridge (estimated percentage).',
       '- Bluetooth Classic / LE: Windows battery property plus WinRT connection/type data.',
       '  Requires an existing Windows pairing and battery reporting by the device/driver.',
       '- Standard HID Battery Strength (page 6, usage 0x20) and State of Charge',
       '  (page 0x85, usage 0x64/0x65) feature reports, logical range 0..100 or 0..255.',
       '  Mouse/headset must also be identifiable from HID collection or product name.','',
       f'## HaloBattery: {len(MODULES)} enabled provider modules','',
       'Upstream commit: `3c2a07260ee0946879dbf4851939506ee20ef72f` (MIT).',
       'Descriptions below are extracted from the pinned provider source. Specific product IDs,',
       'firmware restrictions, evidence and known limitations are in the linked Python file.',
       'No keyboard, phone or gamepad status is displayed by this frontend.','',
       '| Module | Upstream scope |','| --- | --- |']
for module in MODULES:
    path=root/'backend'/'providers'/f'{module}.py'
    doc=ast.get_docstring(ast.parse(path.read_text(encoding='utf-8-sig'))) or module
    summary=' '.join(doc.split('\n\n')[0].split()).replace('|','/')
    if len(summary)>210:summary=summary[:207]+'...'
    lines.append(f'| [{module}](backend/providers/{module}.py) | {summary} |')
lines+=['','## HeadsetControl 4.3.0 USB battery support','',
        'Only rows marked with battery support on All/Windows in the exact 4.3.0 source',
        'README are listed. Receiver revisions can have different support.','',
        '| Device family | Upstream platform |','| --- | --- |']
hsc=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else None
if hsc:
    for line in hsc.read_text(encoding='utf-8').splitlines():
        if not line.startswith('|'):continue
        fields=[x.strip() for x in line.strip('|').split('|')]
        if len(fields)>4 and fields[3].lower() in ('x','r') and (fields[1]=='All' or 'Windows' in fields[1]):
            lines.append(f'| {fields[0]} | {fields[1]} |')
(root/'SUPPORT.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
print('Support inventory generated.')
