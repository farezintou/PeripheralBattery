import sys
import unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'backend'))
from snapshot import normalize,MODULES
from providers.base import DeviceStatus
from generic_hid import percent

class BatteryTests(unittest.TestCase):
    def test_zero_is_real_battery(self):
        self.assertEqual(normalize(DeviceStatus('a','Mouse',0,kind='mouse'))['level'],0)
    def test_unknown_is_not_zero(self):
        self.assertEqual(normalize(DeviceStatus('a','Mouse',None,kind='mouse'))['level'],-1)
    def test_invalid_and_offline_are_not_current(self):
        for level in (-1,101,True):
            self.assertEqual(normalize(DeviceStatus('a','Mouse',level,kind='mouse'))['level'],-1)
        self.assertEqual(normalize(DeviceStatus('a','Mouse',60,online=False,kind='mouse'))['level'],-1)
    def test_stale_is_not_current(self):
        self.assertEqual(normalize(DeviceStatus('a','Mouse',60,kind='mouse',polling_stale=True))['level'],-1)
    def test_coarse_is_labeled(self):
        row=normalize(DeviceStatus('a','Mouse',55,approx='about 55% (medium)',kind='mouse'))
        self.assertEqual(row['level'],55);self.assertTrue(row['approximate'])
    def test_charging_placeholder_is_unknown(self):
        self.assertEqual(normalize(DeviceStatus('a','Mouse',100,approx='on cable, charging',kind='mouse'))['level'],-1)
    def test_id_is_hashed(self):
        self.assertNotIn('00:11:22:33:44:55',normalize(DeviceStatus('00:11:22:33:44:55','Mouse',40,kind='mouse'))['key'])
    def test_kind_fallback_does_not_override_keyboard(self):
        self.assertIsNone(normalize(DeviceStatus('a','Keyboard',40,kind='keyboard'),'mouse'))
        self.assertEqual(normalize(DeviceStatus('a','Mouse',40),'mouse')['kind'],'mouse')
    def test_only_selected_readers(self):
        self.assertNotIn('phone_link',MODULES);self.assertNotIn('logitech_g435_rtk',MODULES)
    def test_hid_range(self):
        self.assertEqual(percent(0,0,255),0);self.assertEqual(percent(255,0,255),100)
        self.assertEqual(percent(50,0,100),50);self.assertIsNone(percent(256,0,255))

if __name__=='__main__':unittest.main()
