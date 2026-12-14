import argparse
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory
from uuid import UUID, uuid5
import xml.etree.ElementTree as ET
from zipfile import ZIP_DEFLATED, ZipFile


ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "src/AncAd.Latex2Cad/AncAd.Latex2Cad.csproj"
PACKAGING = ROOT / "packaging"
BUNDLE = "ANCAD_Latex2CAD.bundle"
SDK_VERSIONS = {"AutoCAD2020": "23.1.0", "AutoCAD2021-2024": "24.0.0"}
RUNTIME_FILES = ("AncAd.Latex2Cad.dll", "WpfMath.dll", "XamlMath.Shared.dll")


def build_plugin(build_dir, sdk_version, version):
    output = build_dir / "payload"
    print(f"Building {build_dir.name} with AutoCAD.NET {sdk_version}", flush=True)
    subprocess.run(
        [
            "dotnet", "build", str(PROJECT),
            "--configuration", "Release",
            "--artifacts-path", str(build_dir),
            "--output", str(output),
            f"-p:AutoCADSdkVersion={sdk_version}",
            f"-p:Version={version}",
        ],
        check=True,
    )
    return output


def write_package(archive, builds, version):
    manifest = ET.parse(PACKAGING / "PackageContents.xml").getroot()
    upgrade_code = UUID(manifest.attrib["UpgradeCode"])
    manifest.set("AppVersion", version)
    manifest.set("ProductCode", f"{{{str(uuid5(upgrade_code, version)).upper()}}}")

    with ZipFile(archive, "w", ZIP_DEFLATED) as package:
        package.writestr(
            f"{BUNDLE}/PackageContents.xml",
            ET.tostring(manifest, encoding="utf-8", xml_declaration=True),
        )
        for folder, output in builds.items():
            for name in RUNTIME_FILES:
                package.write(output / name, f"{BUNDLE}/Contents/{folder}/{name}")
        package.write(PACKAGING / "INSTALL.md", "INSTALL.md")
        for name in ("XamlMath-MIT.md", "XamlMath-Fonts.md"):
            package.write(PACKAGING / "licenses" / name, f"licenses/{name}")


def main():
    parser = argparse.ArgumentParser(description="Build the manual-install ZIP for AutoCAD.")
    parser.add_argument("tag", help="Release tag of the form vMAJOR.MINOR.PATCH")
    args = parser.parse_args()
    if not re.fullmatch(r"v(0|[1-9][0-9]*)(\.(0|[1-9][0-9]*)){2}", args.tag):
        parser.error("tag must be of the form vMAJOR.MINOR.PATCH")

    version = args.tag[1:]
    output = ROOT / "artifacts"
    output.mkdir(exist_ok=True)
    name = f"ANCAD_Latex2CAD-manual-install-{args.tag}.zip"
    with TemporaryDirectory(dir=output) as temp:
        staging = Path(temp)
        builds = {
            folder: build_plugin(staging / folder, sdk, version)
            for folder, sdk in SDK_VERSIONS.items()
        }
        archive = staging / name
        write_package(archive, builds, version)
        archive.replace(output / name)
    print(output / name)


if __name__ == "__main__":
    main()
