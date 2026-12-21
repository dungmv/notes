"""Run from the repository root against an isolated local Notes backend on port 28080.
Creates a disposable user and uploads a random blob. Requires PyYAML.
"""
import yaml,json,uuid,os,base64,re,hashlib
from pathlib import Path
from urllib.request import Request,urlopen
from urllib.error import HTTPError
from concurrent.futures import ThreadPoolExecutor
api=Path("api")
env={v["name"] for v in yaml.safe_load((api/"environments/local.yaml").read_text(encoding="utf8"))["variables"]}
for f in api.rglob("*.yaml"):
    text=f.read_text(encoding="utf8")
    doc=yaml.safe_load(text)
    assert set(re.findall(r"{{(\w+)}}",text))<=env, f
    if f.stem=="_folder":
        assert sorted(doc["order"])==sorted(p.stem for p in f.parent.glob("*.yaml") if p!=f)
    if doc.get("body",{}).get("type")=="json": json.loads(doc["body"]["content"])
print("YAML, order, variables, JSON OK")
base="http://127.0.0.1:28080/v1/"
headers={}
def call(path,data=None,want=200):
    try:
        req=Request(base+path, headers={"Content-Type":"application/json",**headers}, data=None if data is None else json.dumps(data).encode())
        with urlopen(req,timeout=15) as r:
            assert r.status==want,(path,r.status)
            return json.loads(r.read() or b"{}")
    except HTTPError as e:
        msg=e.read()
        assert e.code==want,(path,e.code,msg[:300])
        return json.loads(msg)
b64=lambda n:base64.b64encode(os.urandom(n)).decode()
reg=call("auth/register",dict(email=str(uuid.uuid4())+"@example.com",auth_key_b64=b64(32),kdf_salt_b64=b64(32),kdf_params=dict(alg="argon2id",m_kib=65536,t=3,p=1),wrapped_amk_b64=b64(64),device_id=str(uuid.uuid4()),device_name="fixture",platform="windows"))
headers["Authorization"]="Bearer "+reg["access_token"]
headers["X-Device-Id"]=reg["device_id"]
head=call("sync/status")
call("sync/pull",want=428)
headers["X-Sync-Epoch"]=str(uuid.uuid4())
call("sync/pull",want=409)
headers["X-Sync-Epoch"]=head["sync_epoch"]
assert call("sync/pull")["next_cursor"]==0
print("status, 428, 409, pull OK")
content=os.urandom(12345)
sha=hashlib.sha256(content).hexdigest()
payload=dict(content_hash=os.urandom(32).hex(),byte_size=len(content),ciphertext_sha256=sha)
def presign():
    return call("blobs/presign-upload",payload)
def put(item,data):
    req=Request(item['upload_url'],method="PUT",data=data)
    if 'x-amz-checksum-sha256' in item['upload_url'].lower():
        req.add_header("x-amz-checksum-sha256",base64.b64encode(bytes.fromhex(sha)).decode())
    with urlopen(req,timeout=15) as result: assert result.status==200
def complete(item,status=204):
    return call("blobs/complete-upload",dict(upload_token=item["upload_token"]),status)
bad=presign()
print("Checksum signed:", "x-amz-checksum-sha256" in bad["upload_url"].lower())
try:
    put(bad,bytes([content[0]^1])+content[1:])
except HTTPError as e:
    assert e.code in (400,403),e.code
    print("PUT rejected",e.code)
else:
    assert complete(bad,422)["code"]=="blob_checksum_mismatch"
    print("complete rejected 422")
call("blobs/presign-download?hash="+payload["content_hash"],want=404)
a,b=presign(),presign()
assert not a["exists"] and not b["exists"]
put(a,content)
put(b,content)
with ThreadPoolExecutor(3) as pool:
    list(pool.map(complete,[a,a,b]))
complete(a)
assert presign()["exists"]
try: put(a,b'Y'*len(content))
except HTTPError as e: assert e.code in (400,403)
download=call("blobs/presign-download?hash="+payload["content_hash"])
assert urlopen(download["download_url"],timeout=15).read()==content
call("blobs/presign-upload",{**payload,"ciphertext_sha256":"0"*64},409)
print("404, retry, concurrent completion, immutable final object, 409 OK")
