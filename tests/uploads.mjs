// Run against a disposable database. Creates three accounts and sample content.
import { HubConnectionBuilder } from '../frontend/node_modules/@microsoft/signalr/dist/cjs/index.js';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
const base = 'http://127.0.0.1:51879/api';
async function request(path, token, body, status = 200, binary = false) {
  const json = body && !(body instanceof FormData);
  const res = await fetch(base + path, {
    method: body ? 'POST' : 'GET',
    headers: { ...(token && {Authorization: 'Bearer ' + token}), ...(json && {'Content-Type':'application/json'}) },
    body: json ? JSON.stringify(body) : body,
  });
  if (res.status !== status) throw Error(path + ' ' + res.status + ' ' + await res.text());
  if (binary) return Buffer.from(await res.arrayBuffer());
  const text = await res.text();
  return text && status === 200 ? JSON.parse(text) : null;
}
async function account() {
  const info = {email:randomUUID()+'@example.com',password:randomUUID(),firstName:'Анна',lastName:'Тест'};
  const registered = await request('/auth/regist',null,info);
  await request('/auth/regist',null,info,409);
  const {token} = await request('/auth/login',null,info);
  const claims = JSON.parse(Buffer.from(token.split('.')[1], 'base64url'));
  assert.deepEqual(Object.values(claims).filter(x => ![claims.iss, claims.aud, claims.exp].includes(x)), [registered.id]);
  const {id} = await request('/auth/me',token);
  const profile = await request('/users/profile',token);
  assert.equal(profile.id,registered.id);
  assert.equal(Date.parse(profile.createdAt),Date.parse(registered.createdAt));
  return {id,token};
}
const a = await account(), b = await account(), c = await account();
const count = async token => (await request('/notifications/count', token)).unreadCount;
await request('/notifications/count', null, null, 401);
assert.equal(await count(a.token), 0);
const edited = await fetch(base+'/users/profile', {
  method:'PUT', headers:{Authorization:'Bearer '+a.token,'Content-Type':'application/json'},
  body:JSON.stringify({firstName:'Мария',lastName:'Семёнова'}),
});
assert.ok(edited.ok);
assert.equal((await request('/auth/me',a.token)).lastName,'Семёнова');
const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=', 'base64');
function upload(data) {
  const form = new FormData();
  form.append('file',new Blob([data]),'Проверка.png');
  return form;
}
const hub = new HubConnectionBuilder().withUrl(new URL('/hubs/chat',base).href,
  {accessTokenFactory: () => b.token}).build();
const received = [];
hub.on('ReceiveMessage', message => received.push(message));
await hub.start();
await hub.invoke('SendMessage',a.id,'Привет');
const msg = await request('/messages/'+b.id+'/file',a.token,upload('hello'));
for (let i=0; i<50 && received.length<2; i++) await new Promise(resolve=>setTimeout(resolve,50));
await hub.stop();
assert.equal(received[1].id,msg.id);
assert.equal(received[1].attachment.data,undefined);
const path = '/messages/'+msg.id+'/file';
assert.equal((await request(path,b.token,null,200,true)).toString(),'hello');
await request(path,c.token,null,404);
const history = await request('/messages/'+a.id,b.token);
assert.equal(history[0].attachment,null);
assert.equal(history[1].attachment.size,5);
const plain = await request('/posts',a.token,{text:'Текст'});
assert.equal((await request('/posts/'+plain.id+'/like',a.token,{})).attachment,null);
await request('/posts/image',a.token,upload('fake'),400);
const post = await request('/posts/image',a.token,upload(png));
await request('/posts/'+post.id+'/like',b.token,{});
const item = (await request('/posts/feed',b.token)).items.find(p=>p.id===post.id);
assert.ok(item.likes.includes(b.id));
assert.equal(item.author.id,a.id);
assert.equal(item.author.lastName,'Семёнова');
assert.equal(item.author.email,undefined);
assert.equal(item.attachment.imageType,'image/png');
assert.equal(item.attachment.data,undefined);
assert.deepEqual(await request('/posts/'+post.id+'/image',b.token,null,200,true),png);
await request('/users',a.token);
const profile = await request('/users/profile/avatar',a.token,upload(png));
assert.deepEqual(await request(profile.avatarUrl.slice(4),null,null,200,true),png);
const friends = '/users/me/friend-requests';
const invitation = await request(friends+'/'+b.id,a.token,{});
assert.equal((await request(friends,b.token))[0].id,invitation.id);
assert.equal(await count(b.token),1);
assert.equal(await count(a.token),1);
const second = await request(friends+'/'+a.id,c.token,{});
assert.equal(await count(a.token),2);
await request(friends+'/'+second.id+'/read',a.token,{},204);
assert.equal(await count(a.token),1);
await request(friends+'/'+invitation.id+'/accept',b.token,{},204);
assert.equal((await request('/users/me/friends',a.token))[0].id,b.id);
await request('/comments',a.token,{postId:post.id,text:'Привет'});
const [comment] = await request('/comments/'+post.id,b.token);
assert.equal(comment.text,'Привет');
assert.equal(comment.author.avatarUrl,profile.avatarUrl);
assert.equal(comment.author.firstName,'Мария');
const inbox = token => request('/posts/notifications',token);
const [like] = await inbox(a.token);
assert.equal(like.postId,post.id);
assert.equal(like.firstName,'Анна');
assert.equal(like.isRead,false);
assert.equal((await inbox(a.token)).length,1);
assert.deepEqual(await inbox(c.token),[]);
const read = '/posts/notifications/'+like.id+'/read';
await request(read,c.token,{},404);
await request(read,a.token,{},204);
assert.equal(await count(a.token),0);
await request('/posts/'+post.id+'/like',b.token,{});
assert.deepEqual(await inbox(a.token),[{...like,isRead:true}]);
const remove = async path => {
  const res = await fetch(base + path, {method:'DELETE', headers:{Authorization:'Bearer '+b.token}});
  assert.ok(res.ok);
};
await remove('/posts/'+post.id+'/like');
assert.deepEqual(await inbox(a.token),[]);
await request('/posts/'+plain.id+'/like',b.token,{});
assert.equal((await inbox(a.token))[0].preview,'Текст');
await request(friends+'/'+second.id+'/decline',a.token,{},204);
const retry = await request(friends+'/'+a.id,c.token,{});
assert.notEqual(retry.id,second.id);
await request(friends+'/'+second.id+'/accept',a.token,{},404);
const outcomes = await Promise.all(['accept','decline'].map(async action => {
  const res = await fetch(base + friends + '/' + retry.id + '/' + action,
    {method:'POST', headers:{Authorization:'Bearer '+a.token}});
  return res.status;
}));
assert.deepEqual(outcomes.sort(),[204,409]);
const deleted = await fetch(base+'/users/profile/avatar',{method:'DELETE',headers:{Authorization:'Bearer '+a.token}});
assert.ok(deleted.ok);
await request(profile.avatarUrl.slice(4),null,null,404);
console.log('OK');

// Optional boundary checks write about 155 MiB to the disposable database.
if (process.env.TEST_UPLOAD_LIMITS === '1') {
  const chat = '/messages/' + b.id + '/file';
  for (const [route, mb, photo] of [
    ['/users/profile/avatar', 5, true], ['/posts/image', 25, true],
    [chat, 25, true], [chat, 100, false],
  ]) {
    const data = Buffer.alloc(mb * 1024 * 1024 + 1);
    if (photo) png.copy(data);
    await request(route, a.token, upload(data.subarray(0, -1)));
    await request(route, a.token, upload(data), 400);
    console.log(mb + ' MiB accepted, one extra byte rejected');
  }
}
