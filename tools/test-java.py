"""Pure Java regressions; supply the upstream android-json test helper JAR.
Coordinate: com.vaadin.external.google:android-json:0.0.20131108.vaadin1
This test-only helper is not bundled in the public source package.
"""
from pathlib import Path
import argparse,os,subprocess,tempfile
ROOT=Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--json-jar',type=Path,required=True);a=p.parse_args()
java=Path(os.environ['JAVA_HOME'])/'bin'/('java.exe' if os.name=='nt' else 'java');javac=java.with_name('javac.exe' if os.name=='nt' else 'javac')
names=['MobileDisplay','TouchGestureEngine','EdgeToolsGeometry','FloatingToolsPosition','MobileRequestState','MobileMessages','MobileVpnConfig','DeploymentConfig','QuickToolsOptions']
sources=[]
for name in names:
    candidates=[ROOT/'android/src/cn/niguang/launcher'/f'{name}.java',ROOT/'android-integrated/app/src/main/java/cn/niguang/launcher'/f'{name}.java']
    sources.append(next(x for x in candidates if x.exists()))
tests=['MobileTouchTests','FloatingToolsPositionTests','MobileRequestStateTests','MobileMessagesTests','MobileVpnConfigTests','AdaptiveDisplayTests','DeploymentConfigTests']
with tempfile.TemporaryDirectory(prefix='niguang-java-tests-') as directory:
    subprocess.run([str(javac),'-encoding','UTF-8','-cp',str(a.json_jar),'-d',directory,*map(str,sources),*[str(ROOT/'tests'/f'{x}.java') for x in tests]],check=True)
    for test in tests:subprocess.run([str(java),'-cp',directory+os.pathsep+str(a.json_jar),'cn.niguang.launcher.'+test],check=True)
