"""Build a minimal release archive from an already compiled Release DLL."""
from hashlib import sha256
from pathlib import Path
from xml.etree import ElementTree
from zipfile import ZIP_DEFLATED, ZipFile


def main():
    root = Path(__file__).resolve().parent
    version = ElementTree.parse(root / 'KK_WardrobeRelay.csproj').findtext('PropertyGroup/Version')
    dll = root / 'bin/Release/net35/KK_WardrobeRelay.dll'
    output = root / 'dist' / f'KK-WardrobeRelay-v{version}.zip'
    files = {'BepInEx/plugins/' + dll.name: dll.read_bytes()}
    for name in ('README.md', 'LICENSE', 'CHANGELOG.md', 'docs/relay.svg'):
        files['docs/KK-WardrobeRelay/' + name] = (root / name).read_bytes()
    output.parent.mkdir(exist_ok=True)
    with ZipFile(output, 'w', compression=ZIP_DEFLATED) as archive:
        for name, data in files.items():
            archive.writestr(name, data)
    with ZipFile(output) as archive:
        if archive.namelist() != list(files) or any(archive.read(n) != data for n, data in files.items()):
            raise RuntimeError('Unexpected archive contents')
    digest = sha256(output.read_bytes()).hexdigest()
    output.with_suffix('.zip.sha256').write_bytes(f'{digest}  {output.name}\n'.encode('ascii'))
    print(output, digest)


if __name__ == '__main__':
    main()
