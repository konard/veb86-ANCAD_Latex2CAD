import argparse
import xml.etree.ElementTree as ET
from pathlib import Path
from uuid import UUID
from zipfile import ZipFile


def verify_release(path, tag):
    bundle = "ANCAD_Latex2CAD.bundle"
    manifest_path = f"{bundle}/PackageContents.xml"
    dll_name = "AncAd.Latex2Cad.dll"
    folders = {
        "AutoCAD2020": ("R23.1", "R23.1"),
        "AutoCAD2021-2024": ("R24.0", "R24.3"),
    }
    expected = {
        manifest_path, "INSTALL.md", "licenses/XamlMath-MIT.md", "licenses/XamlMath-Fonts.md",
    }
    for folder in folders:
        for dll in (dll_name, "WpfMath.dll", "XamlMath.Shared.dll"):
            expected.add(f"{bundle}/Contents/{folder}/{dll}")

    assert path.name == f"ANCAD_Latex2CAD-manual-install-{tag}.zip", path.name
    with ZipFile(path) as archive:
        names = archive.namelist()
        assert len(names) == len(expected) and set(names) == expected, names
        assert archive.testzip() is None, "A ZIP entry failed its CRC check"
        manifest = ET.fromstring(archive.read(manifest_path))
        assert manifest.tag == "ApplicationPackage", manifest.tag
        assert manifest.attrib["SchemaVersion"] == "1.0", manifest.attrib
        assert manifest.attrib["AutodeskProduct"] == "AutoCAD", manifest.attrib
        assert manifest.attrib["AppVersion"] == tag[1:], manifest.attrib
        assert UUID(manifest.attrib["ProductCode"]) != UUID(manifest.attrib["UpgradeCode"])
        components = manifest.findall("./Components/ComponentEntry")
        assert len(components) == len(folders), len(components)
        expected_modules = {
            f"./Contents/{folder}/{dll_name}": bounds for folder, bounds in folders.items()
        }
        for component in components:
            assert component.attrib["AppType"] == ".Net", component.attrib
            assert component.attrib["LoadOnAutoCADStartup"] == "True", component.attrib
            bounds = expected_modules.pop(component.attrib["ModuleName"])
            runtime = component.find("RuntimeRequirements").attrib
            assert (runtime["OS"], runtime["Platform"]) == ("Win64", "AutoCAD"), runtime
            assert (runtime["SeriesMin"], runtime["SeriesMax"]) == bounds, runtime

        for name in names:
            if name.endswith(".dll"):
                with archive.open(name) as dll:
                    assert dll.read(2) == b"MZ", name

        old, current = (archive.read(f"{bundle}/Contents/{folder}/{dll_name}") for folder in folders)
        assert old != current, "Both AutoCAD ranges contain the same plugin build"


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Check the contents of the AutoCAD release ZIP.")
    parser.add_argument("archive", type=Path)
    parser.add_argument("tag")
    args = parser.parse_args()
    verify_release(args.archive, args.tag)
    print(f"Verified {args.archive}")
