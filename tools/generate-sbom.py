from pathlib import Path
import json,hashlib
R=Path(__file__).resolve().parents[1]
java=json.loads((R/'third-party/android-source-lock.json').read_text())['runtime_components']
go=json.loads((R/'third-party/go-module-source-lock.json').read_text())['modules']
native=json.loads((R/'reports/native-build.json').read_text())
components=[]
def add(name,version,license,scope,source=None,hash=None):
 i={'type':'library','bom-ref':name+'@'+version,'name':name,'version':version,'licenses':[{'expression':license}],'properties':[{'name':'niguang:scope','value':scope}]}
 if source:i['externalReferences']=[{'type':'distribution','url':source}]
 if hash:i['hashes']=[{'alg':'SHA-256','content':hash}]
 components.append(i)
for i in java:add(i['group']+':'+i['name'],i['version'],i['selected_license'],'APK Java/Kotlin runtime',i['source_url'],i['sha256'])
glic={'github.com/google/btree':'Apache-2.0','golang.zx2c4.com/wireguard':'MIT','golang.zx2c4.com/wintun':'MIT','gvisor.dev/gvisor':'Apache-2.0'}
for i in go:add(i['module'],i['version'],glic.get(i['module'],'BSD-3-Clause'),'Go module source closure (may include build/test-only packages)',i['url'],i['sha256'])
for args in [('moonlight-android','12.1','GPL-3.0-only','modified vendored source'),('moonlight-common-c','8af4562af672dd6b9ed28553ead172984fd9a683','GPL-3.0-only','modified native source; PKCS7 compatibility patch'),('Mbed TLS','3.6.8','Apache-2.0','linked native crypto, selected dual-license option'),('Opus','1.6.1','BSD-3-Clause','linked native codec'),('WireGuard Android','1.0.20260102','Apache-2.0','non-root Java and JNI source'),('Go runtime','1.24.3','BSD-3-Clause','linked runtime plus upstream CLOCK_BOOTTIME patch'),('ENet','d3a323fc8b9559786ee059205db74e8027c756f7','MIT','native transport'),('nanors','pinned common-c snapshot','MIT','retained upstream native source'),('Reed-Solomon','pinned common-c snapshot','BSD-2-Clause','native FEC; original copyright headers retained'),('SDL-derived controller/minisdl fragments','Moonlight v12.1 snapshot','Zlib','native fragments; see retained file notices'),('Android cpufeatures','NDK 28.2.13676358','BSD-2-Clause','linked ancillary source')]:add(*args)
bom={'bomFormat':'CycloneDX','specVersion':'1.6','version':1,'metadata':{'component':{'type':'application','name':'niguang的远控','version':'1.1.0','licenses':[{'expression':'GPL-3.0-only'}]}},'components':components,'properties':[{'name':'niguang:coverage','value':'Resolved application runtime dependencies and corresponding source closure; Android system libraries and build tools are separate.'}]}
(R/'third-party/android-sbom.cdx.json').write_text(json.dumps(bom,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
(R/'third-party/dependencies.json').write_text(json.dumps({'schema':2,'resolved_android_runtime_inventory_complete':True,'native_payload_libraries':len(native['libraries']),'maven_components':len(java),'go_source_modules':len(go),'sbom':'android-sbom.cdx.json','license_index':'license-index.json','system_libraries':['Android libc','Android libm','Android libdl','Android liblog'],'system_library_scope':'Provided by Android, not redistributed as application libraries','build_tools_scope':'Operator-provided NDK/JDK/SDK/Go/CMake/Ninja; applicable notices retained','historical_unreviewed_apks_covered':False},indent=2)+'\n',encoding='utf8')
