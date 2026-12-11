document.addEventListener('DOMContentLoaded',()=>{
 // Tema: kayıtlı seçim yoksa sistem tercihi kullanılır; butona basınca açık/koyu arasında geçilir ve hatırlanır.
 const themeBtn=document.querySelector('#themeToggle');
 if(themeBtn){
  const root=document.documentElement;
  const isDark=()=>root.dataset.theme?root.dataset.theme==='dark':matchMedia('(prefers-color-scheme: dark)').matches;
  const render=()=>{const dark=isDark();themeBtn.textContent=dark?'☀':'☾';themeBtn.setAttribute('aria-label',dark?'Açık temaya geç':'Koyu temaya geç');themeBtn.title=themeBtn.getAttribute('aria-label');};
  themeBtn.addEventListener('click',()=>{root.dataset.theme=isDark()?'light':'dark';try{localStorage.setItem('theme',root.dataset.theme);}catch(e){}render();});
  matchMedia('(prefers-color-scheme: dark)').addEventListener('change',render);
  render();
 }
 // Komut alanı (SAP OK-code): "/" tuşu her ekrandan görünen komut alanına getirir, Esc bırakır.
 // Kod mu arama mı ayrımını sunucu yapar (TCodes.cs); boş komut gönderilmez.
 const okcodes=[...document.querySelectorAll('[data-okcode]')];
 const visibleOkcode=()=>okcodes.find(i=>i.offsetParent!==null&&getComputedStyle(i).visibility!=='hidden');
 document.addEventListener('keydown',e=>{
  if(e.key!=='/'||e.ctrlKey||e.metaKey||e.altKey)return;
  const t=e.target; if(t.isContentEditable||/^(INPUT|TEXTAREA|SELECT)$/.test(t.tagName))return;
  const field=visibleOkcode(); if(!field)return;
  e.preventDefault(); field.focus(); field.select();
 });
 // Kısayollar: Ctrl+D notu düzenlemeye açar, Ctrl+S düzenlenen notu kaydeder (kaydedince okuma ekranına dönülür), Ctrl+H editörde vurgular, Ctrl+U altını çizer.
 document.addEventListener('keydown',e=>{
  if((e.ctrlKey||e.metaKey)&&!e.altKey&&!e.shiftKey&&e.key.toLowerCase()==='h'&&e.target.matches?.('textarea[data-hl-field]')){e.preventDefault(); window.abapHL?.markTextarea(e.target,'yellow'); return;}
  // Ctrl+U: editörde seçili metnin altını çizer (tarayıcının "kaynağı göster"i yerine).
  if((e.ctrlKey||e.metaKey)&&!e.altKey&&!e.shiftKey&&e.key.toLowerCase()==='u'&&e.target.matches?.('textarea[data-hl-field]')){e.preventDefault(); window.abapHL?.markTextarea(e.target,'underline'); return;}
  if(!(e.ctrlKey||e.metaKey)||e.altKey||e.shiftKey||e.repeat)return;
  const key=e.key.toLowerCase();
  if(key==='d'){
   const link=[...document.querySelectorAll('[data-edit-link]')].find(a=>a.offsetParent!==null);
   if(link){e.preventDefault(); link.click();}
  }else if(key==='s'){
   const form=e.target.closest?.('form:has([data-image-tools])')||document.querySelector('form:has([data-image-tools])');
   if(form){e.preventDefault(); form.requestSubmit();}
  }
 });
 for(const field of okcodes){
  field.addEventListener('keydown',e=>{if(e.key==='Escape'){field.value='';field.blur();}});
  field.form?.addEventListener('submit',e=>{if(!field.value.trim()){e.preventDefault();field.focus();}});
 }
 // Kategori/firma ve sayfa listelerinde seçili satır görünür olsun (sayfanın kendisi kaydırılmadan).
 for(const list of document.querySelectorAll('.note-list')){
  const rows=list.querySelectorAll('.active'); const row=rows[rows.length-1]; if(!row)continue;
  const top=row.offsetTop-list.offsetTop;
  if(top+row.offsetHeight>list.scrollTop+list.clientHeight)list.scrollTop=top-list.clientHeight/3;
 }
 // Sayfa listesinde sürükle-bırak ile sıralama; bırakınca yeni sıra sunucuya kaydedilir.
 // Okuma ekranı: soldaki listelerden bir nota/kategoriye tıklanınca sayfa yeniden yüklenir; kaydırma konumu kaybolmasın diye
 // listelerin kaydırması ve sayfanın konumu kısa süreliğine saklanır, yeni sayfada geri konur. Not, ekranın üstünden açılır.
 const layout=document.querySelector('.reading-layout');
 if(layout){
  const KEY='okuma-konum';
  const header=()=>document.querySelector('header.session-bar')?.offsetHeight??0;
  const store=extra=>{try{sessionStorage.setItem(KEY,JSON.stringify({t:Date.now(),y:scrollY,lists:[...layout.querySelectorAll('.note-list')].map(l=>l.scrollTop),...extra}));}catch{}};
  // Okunan yer: ekranın üstündeki ilk görünen satırın not gövdesindeki konumu (data-start + parça içi konum, vurgu işaretleri hariç).
  const readingPos=()=>{
   const body=layout.querySelector('.doc-body'); if(!body)return null;
   const segs=[...body.querySelectorAll('[data-start]')]; if(!segs.length)return null;
   const top=header()+8, r=body.getBoundingClientRect();
   const seg=segs.find(el=>el.getBoundingClientRect().bottom>top)??segs[segs.length-1];
   let pos=+seg.dataset.start;
   const box=seg.getBoundingClientRect();
   if(box.top<top){
    const range=document.caretRangeFromPoint?.(Math.min(box.left+4,r.right-1),top+4);
    const span=range?.startContainer?.parentElement?.closest('[data-o]');
    if(span&&seg.contains(span))pos+=(+span.dataset.o)+range.startOffset;
   }
   return pos;
  };
  // Okuma ekranındaki işlemler (sil, yeni not, firma ekle/adlandır…) sayfayı yeniden yükler: konum korunsun.
  // Düzenleme formu kendi konumunu aşağıda saklar.
  layout.addEventListener('submit',e=>{
   const f=e.target; if(e.defaultPrevented||(f.method||'').toLowerCase()!=='post'||f.querySelector('textarea[name="Body"]'))return;
   store({});
  });
  layout.addEventListener('click',e=>{
   if(e.ctrlKey||e.metaKey||e.shiftKey||e.button!==0)return;
   if(e.target.closest('.note-sidebar a[href]'))store({});
   else if(e.target.closest('[data-edit-link]'))store({edit:readingPos()});
  });
  // Kaydedince/vazgeçince okuma ekranı düzenlenen yerden açılır.
  const editBody=layout.querySelector('.inline-edit textarea[name="Body"]');
  if(editBody){
   const form=editBody.form;
   const keep=()=>store({read:bodyEditor(editBody).offset()});
   form.addEventListener('submit',keep);
   form.querySelector('.actions a[href]')?.addEventListener('click',keep);
  }
  let saved=null; try{saved=JSON.parse(sessionStorage.getItem(KEY)||'null'); sessionStorage.removeItem(KEY);}catch{}
  const lists=[...layout.querySelectorAll('.note-list')];
  if(saved&&Date.now()-saved.t<15000){
   lists.forEach((l,i)=>{if(saved.lists[i]!=null)l.scrollTop=saved.lists[i];});
   const doc=layout.querySelector('.note-document');
   const docTop=doc?doc.getBoundingClientRect().top+scrollY-header()-12:0;
   const stacked=getComputedStyle(layout.querySelector('.note-sidebar')).position!=='sticky'; // telefonda liste notun üstünde
   // Kullanıcı notun hizasına kadar inmişse (ya da telefondaysa) yeni not baştan görünsün; değilse sayfa olduğu yerde kalsın.
   scrollTo({top:stacked||saved.y>docTop?docTop:saved.y,behavior:'instant'});
   // Düzenle: imleç okunan satıra konur, kutu o satır en üstte görünecek şekilde kaydırılır.
   if(editBody&&typeof saved.edit==='number'){
    // Kutu içeriği kadar uzar: imlecin satırı ekranın üst kısmına getirilir.
    const at=bodyEditor(editBody).focusAt(Math.min(saved.edit,editBody.value.length));
    if(at){
     const line=parseFloat(getComputedStyle(at.el).lineHeight)||20;
     const y=at.el.getBoundingClientRect().top+scrollY+at.y-line*2;
     scrollTo({top:Math.max(0,y-header()-60),behavior:'instant'});
    }
   }
   // Kaydet/Vazgeç sonrası: düzenlenen yeri içeren parça ekranın üstüne getirilir.
   if(!editBody&&typeof saved.read==='number'){
    const segs=[...layout.querySelectorAll('.doc-body [data-start]')];
    const seg=segs.filter(el=>+el.dataset.start<=saved.read).pop();
    if(seg&&seg!==segs[0]){
     // Üstteki resimler sonradan yüklenip boy değiştirdikçe parça yerinde tutulur; kullanıcı kaydırınca bırakılır.
     const pin=()=>scrollTo({top:seg.getBoundingClientRect().top+scrollY-header()-24,behavior:'instant'});
     const above=[...layout.querySelectorAll('.doc-body img')].filter(i=>i.compareDocumentPosition(seg)&Node.DOCUMENT_POSITION_FOLLOWING);
     let held=true; const release=()=>{held=false;};
     ['wheel','touchstart','keydown','mousedown'].forEach(t=>addEventListener(t,release,{once:true,passive:true}));
     setTimeout(release,5000);
     for(const img of above){img.loading='eager'; if(!img.complete)img.addEventListener('load',()=>{if(held)pin();},{once:true});}
     pin();
    }
   }
  }
  // Seçili satır listede görünmüyorsa görünür yapılır (sayfa kaydırılmadan).
  for(const l of lists){
   const active=l.querySelector('.active'); if(!active)continue;
   const a=active.getBoundingClientRect(), b=l.getBoundingClientRect();
   if(a.top<b.top||a.bottom>b.bottom)l.scrollTop+=a.top-b.top-b.height/3;
  }
 }
 // Sayfa listesinde çoklu seçim: Shift+tık aralık seçer (açık nottan ya da son tıklanandan), Ctrl+tık tek tek ekler/çıkarır,
 // Esc seçimi kaldırır. Seçili sayfalardan biri sürüklenince hepsi birlikte taşınır (sıralama, alt kategori, soldaki kategori).
 // Normal tık eskisi gibi notu açar.
 const pageList=document.querySelector('.reading-layout .note-sidebar:not(.category-sidebar) .note-list');
 const picks=()=>[...(pageList?.querySelectorAll('.note-row.picked')??[])];
 let pickInfo=null;
 const showPicks=()=>{
  const n=picks().length; if(!pageList)return;
  if(!pickInfo){
   pickInfo=document.createElement('div'); pickInfo.className='pick-info'; pickInfo.setAttribute('aria-live','polite');
   pickInfo.innerHTML='<span><b data-n></b> sayfa seçili · birini sürükle</span><button type="button" class="link-button">Seçimi kaldır</button>';
   pickInfo.querySelector('button').addEventListener('click',()=>{picks().forEach(r=>r.classList.remove('picked')); showPicks();});
   pageList.before(pickInfo);
  }
  pickInfo.hidden=n===0; pickInfo.querySelector('[data-n]').textContent=n;
 };
 if(pageList){
  let anchor=pageList.querySelector('.note-row.active');
  const visibleRows=()=>[...pageList.querySelectorAll('.note-row[data-id]')].filter(r=>!r.hidden);
  // Shift+tık metni seçmesin.
  pageList.addEventListener('mousedown',e=>{if(e.shiftKey&&e.target.closest('.note-row'))e.preventDefault();});
  pageList.addEventListener('click',e=>{
   const row=e.target.closest('.note-row[data-id]'); if(!row||!(e.shiftKey||e.ctrlKey||e.metaKey))return;
   e.preventDefault(); e.stopPropagation();
   if(e.shiftKey){
    const rows=visibleRows(), a=rows.indexOf(anchor&&anchor.isConnected&&!anchor.hidden?anchor:row), b=rows.indexOf(row);
    if(!(e.ctrlKey||e.metaKey))picks().forEach(r=>r.classList.remove('picked'));
    for(let i=Math.min(a,b);i<=Math.max(a,b);i++)rows[i].classList.add('picked');
   } else { row.classList.toggle('picked'); anchor=row; }
   showPicks();
  },true);
  document.addEventListener('keydown',e=>{if(e.key==='Escape'&&picks().length&&!e.target.closest?.('input,textarea,select,[contenteditable]')){picks().forEach(r=>r.classList.remove('picked')); showPicks();}});
 }
 // Sayfa listesinden bir not (ya da seçili notlar) soldaki kategoriye (Projeler'de firmaya) sürüklenip bırakılınca oraya taşınır.
 // Ekran olduğu yerde kalır: notlar bu listeden çıkar, sayılar güncellenir; açık olan not taşındıysa yerine yakınındaki not açılır.
 const moveTargets=document.querySelector('[data-move-targets]');
 if(moveTargets){
  // Açık not taşınıp liste yeniden yüklendiyse "taşındı" mesajı yeni sayfada da gösterilir.
  try{const m=sessionStorage.getItem('tasindi'); sessionStorage.removeItem('tasindi'); const st=document.querySelector('[data-status-text]');
   if(m&&st){st.textContent=m; st.closest('[role=status]')?.setAttribute('data-type','S');}}catch{}
  let row=null;
  document.addEventListener('dragstart',e=>{row=e.target.closest?.('.note-row[data-id]')||null; if(row&&!row.closest('.note-list[data-reorder="true"]'))e.dataTransfer.setData('text/plain',row.dataset.id);},true);
  document.addEventListener('dragend',()=>{row=null; moveTargets.querySelectorAll('.drop-over').forEach(x=>x.classList.remove('drop-over'));},true);
  const target=e=>row?e.target.closest?.('[data-drop-category]'):null;
  moveTargets.addEventListener('dragover',e=>{const t=target(e); if(!t)return; e.preventDefault(); e.dataTransfer.dropEffect='move';
   moveTargets.querySelectorAll('.drop-over').forEach(x=>{if(x!==t)x.classList.remove('drop-over');}); t.classList.add('drop-over');});
  moveTargets.addEventListener('dragleave',e=>{const t=target(e); if(t&&!t.contains(e.relatedTarget))t.classList.remove('drop-over');});
  moveTargets.addEventListener('drop',async e=>{
   const t=target(e); if(!t)return; e.preventDefault(); t.classList.remove('drop-over');
   // Seçili bir sayfa sürüklendiyse seçili sayfaların hepsi taşınır.
   const group=row.classList.contains('picked')?picks():[row];
   const status=document.querySelector('[data-status-text]');
   const searching=!row.closest('.note-list[data-reorder="true"]');
   group.forEach(r=>{r.dataset.moved='1';});
   try{
    const token=moveTargets.querySelector('input[name="__RequestVerificationToken"]').value;
    const done=[]; let where='';
    for(const r of group){
     const res=await fetch('/Notes/MoveTo',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token},
      body:JSON.stringify({id:+r.dataset.id,categoryId:+t.dataset.dropCategory,companyId:t.dataset.dropCompany?+t.dataset.dropCompany:null})});
     if(!res.ok)throw new Error(res.status);
     const j=await res.json(); where=j.category;
     if(j.moved)done.push(r); else delete r.dataset.moved;
    }
    const title=r=>r.querySelector('.note-title')?.textContent.trim()??'Not';
    if(!done.length){if(status)status.textContent=group.length===1?`"${title(group[0])}" zaten "${where}" içinde.`:`Seçili sayfalar zaten "${where}" içinde.`; return;}
    if(status){status.textContent=done.length===1?`"${title(done[0])}" "${where}" kategorisine taşındı.`:`${done.length} sayfa "${where}" kategorisine taşındı.`; status.closest('[role=status]')?.setAttribute('data-type','S');}
    group.forEach(r=>r.classList.remove('picked')); showPicks();
    // Arama sonuçlarında notlar listede kalır, sadece kategorisi değişir; kategori listesinde ise listeden çıkar.
    if(searching){done.forEach(r=>{const d=r.querySelector('.note-date'); if(d)d.textContent=where; delete r.dataset.moved;}); return;}
    const open=done.find(r=>r.classList.contains('active')), wasOpen=!!open;
    // Açık not taşındıysa yerine listede hemen altındaki (yoksa üstündeki) taşınmayan not açılır.
    const sib=dir=>{let el=open?.[dir]; while(el&&!(el.matches('.note-row[data-id]')&&!done.includes(el)))el=el[dir]; return el;};
    const nextOpen=open?(sib('nextElementSibling')??sib('previousElementSibling'))?.dataset.id:null;
    const counts=(id,delta)=>{const c=moveTargets.querySelector(`.category-row[data-drop-category="${id}"]:not(.company-row) .category-row-count`); if(c&&/^\d+$/.test(c.textContent.trim()))c.textContent=+c.textContent.trim()+delta;};
    counts(t.dataset.dropCategory,done.length); counts(moveTargets.querySelector('.category-row.active:not(.company-row)')?.dataset.dropCategory,-done.length);
    done.forEach(r=>r.remove());
    reorderList?.querySelectorAll('.note-group').forEach(g=>{let n=0,el=g.nextElementSibling; while(el&&!el.matches('.note-group')){if(el.matches('.note-row'))n++; el=el.nextElementSibling;} const c=g.querySelector('[data-group-count]'); if(c)c.textContent=n; g.classList.toggle('is-empty',n===0);});
    if(wasOpen){
     // Sayfa yeniden açılınca kaydırma konumları (sayfa ve listeler) aynen geri konur (okuma-konum, yukarıda).
     try{
      sessionStorage.setItem('tasindi',status?.textContent??'');
      sessionStorage.setItem('okuma-konum',JSON.stringify({t:Date.now(),y:scrollY,lists:[...document.querySelectorAll('.reading-layout .note-list')].map(l=>l.scrollTop)}));
     }catch{}
     const u=new URL(location.href); u.searchParams.delete('edit');
     if(nextOpen)u.searchParams.set('note',nextOpen); else u.searchParams.delete('note');
     location.href=u;
    }
   }catch{group.forEach(r=>delete r.dataset.moved); alert('Not taşınamadı; sayfa yenilenecek.'); location.reload();}
  });
 }
 // Diğer ekranlarda (alt kategoriler, kod pratiği…) form gönderilip aynı sayfaya dönülünce kaydırma konumu korunur.
 if(!layout){
  const PKEY='sayfa-konum';
  document.addEventListener('submit',e=>{
   const f=e.target; if(e.defaultPrevented||(f.method||'').toLowerCase()!=='post')return;
   try{sessionStorage.setItem(PKEY,JSON.stringify({t:Date.now(),path:location.pathname,y:scrollY}));}catch{}
  });
  try{
   const s=JSON.parse(sessionStorage.getItem(PKEY)||'null'); sessionStorage.removeItem(PKEY);
   // Sonuca bağlantı (#sonuc gibi) varsa tarayıcı oraya gider; yoksa eski konuma dönülür.
   if(s&&Date.now()-s.t<15000&&s.path===location.pathname&&!location.hash)scrollTo({top:s.y,behavior:'instant'});
  }catch{}
 }
 const reorderList=document.querySelector('.note-list[data-reorder="true"]');
 // Okuma ekranında sayfa sürüklenirken liste kenarına yaklaşınca liste kendi içinde kayar (sıralama/alt kategoriye taşıma için).
 if(reorderList){
  let noteDrag=false;
  document.addEventListener('dragstart',e=>{noteDrag=!!e.target.closest?.('.note-row');},true);
  document.addEventListener('dragend',()=>{noteDrag=false; dragScroll.stop();},true);
  document.addEventListener('drop',()=>dragScroll.stop(),true);
  document.addEventListener('dragover',e=>{
   if(!noteDrag)return;
   const r=reorderList.getBoundingClientRect();
   if(e.clientX<r.left||e.clientX>r.right){dragScroll.stop(); return;}
   dragScroll.update(reorderList,e.clientY,r.top,r.bottom);
  });
 }
 // Alt kategori grupları açılıp kapanır: başlığa tıkla. Kapalı gruplar bu tarayıcıda kategori bazında hatırlanır;
 // açık olan notun grubu her zaman açık gelir. Kapalı grubun başlığına sürüklenen sayfa da o gruba geçer (gizli kalır).
 const GKEY='kapali-gruplar', gcat=new URLSearchParams(location.search).get('category')??'';
 const closedSet=()=>{try{return new Set(JSON.parse(localStorage.getItem(GKEY)||'[]'));}catch{return new Set();}};
 const OKEY='acik-firmalar', openSet=()=>{try{return new Set(JSON.parse(localStorage.getItem(OKEY)||'[]'));}catch{return new Set();}};
 const applyGroups=()=>{
  for(const g of reorderList?.querySelectorAll('.note-group')??[]){
   const closed=g.classList.contains('collapsed');
   g.querySelector('[data-group-toggle]')?.setAttribute('aria-expanded',String(!closed));
   let el=g.nextElementSibling; while(el&&!el.matches('.note-group')){if(el.matches('.note-row'))el.hidden=closed&&!el.classList.contains('dragging'); el=el.nextElementSibling;}
  }
 };
 if(reorderList){
  const closed=closedSet(), opened=openSet();
  for(const g of reorderList.querySelectorAll('.note-group')){
   let el=g.nextElementSibling, hasActive=false; while(el&&!el.matches('.note-group')){if(el.matches('.note-row.active'))hasActive=true; el=el.nextElementSibling;}
   const key=gcat+':'+g.dataset.sub;
   // Projeler'deki firma grupları başta kapalıdır (açılanlar hatırlanır); açık notun ve ⚙ ile seçilen firmanın grubu açık gelir.
   if(g.classList.contains('company-group')){if(!opened.has(key)&&!hasActive&&!g.classList.contains('is-current'))g.classList.add('collapsed');}
   else if(closed.has(key)&&!hasActive)g.classList.add('collapsed');
  }
  applyGroups();
  reorderList.addEventListener('click',e=>{
   const btn=e.target.closest('[data-group-toggle]'); if(!btn)return;
   const g=btn.closest('.note-group'); g.classList.toggle('collapsed'); applyGroups();
   const key=gcat+':'+g.dataset.sub;
   if(g.classList.contains('company-group')){
    const set=openSet(); if(g.classList.contains('collapsed'))set.delete(key); else set.add(key);
    try{localStorage.setItem(OKEY,JSON.stringify([...set]));}catch{}
    return;
   }
   const set=closedSet();
   if(g.classList.contains('collapsed'))set.add(key); else set.delete(key);
   try{localStorage.setItem(GKEY,JSON.stringify([...set]));}catch{}
  });
 }
 if(reorderList){
  let dragged=null, before=null, beforeGroup=null;
  const ids=()=>[...reorderList.querySelectorAll('.note-row')].map(r=>+r.dataset.id);
  // Alt kategori grupları: satırın üstündeki ilk başlık onun alt kategorisidir ("" = Genel).
  const groupOf=row=>{let el=row.previousElementSibling; while(el&&!el.matches('.note-group'))el=el.previousElementSibling; return el?el.dataset.sub:null;};
  const recount=()=>reorderList.querySelectorAll('.note-group').forEach(g=>{
   let n=0, el=g.nextElementSibling; while(el&&!el.matches('.note-group')){if(el.matches('.note-row'))n++; el=el.nextElementSibling;}
   const c=g.querySelector('[data-group-count]'); if(c)c.textContent=n; g.classList.toggle('is-empty',n===0);
  });
  let carried=[]; // dragged ile birlikte taşınan diğer seçili sayfalar (listedeki sırayla)
  reorderList.addEventListener('dragstart',e=>{
   dragged=e.target.closest('.note-row'); if(!dragged)return;
   before=ids().join(); beforeGroup=groupOf(dragged); dragged.classList.add('dragging');
   carried=dragged.classList.contains('picked')?picks():[dragged];
   carried.forEach(r=>r.classList.add('dragging'));
   if(carried.length>1){const g=document.createElement('div'); g.className='subcat-ghost'; g.textContent=`${carried.length} sayfa`; document.body.append(g); e.dataTransfer.setDragImage(g,16,16); setTimeout(()=>g.remove(),0);}
   e.dataTransfer.effectAllowed='move'; e.dataTransfer.setData('text/plain',dragged.dataset.id);
  });
  reorderList.addEventListener('dragover',e=>{
   if(!dragged)return; e.preventDefault();
   const head=e.target.closest('.note-group'); if(head){head.after(dragged); return;}
   const over=e.target.closest('.note-row'); if(!over||over===dragged)return;
   const box=over.getBoundingClientRect();
   over.parentNode.insertBefore(dragged, e.clientY<box.top+box.height/2?over:over.nextSibling);
  });
  reorderList.addEventListener('drop',e=>e.preventDefault());
  reorderList.addEventListener('dragend',async()=>{
   if(!dragged)return; const row=dragged; row.classList.remove('dragging'); dragged=null;
   const group=carried; carried=[]; group.forEach(r=>r.classList.remove('dragging'));
   if(row.dataset.moved){applyGroups(); return;} // soldaki bir kategoriye taşındı (yukarıda): sıralama kaydedilmez
   // Seçili sayfalar bırakılan sayfanın yerine, listedeki sıralarıyla toplanır.
   if(group.length>1){const i=group.indexOf(row); for(const r of group.slice(0,i))row.before(r); let ref=row; for(const r of group.slice(i+1)){ref.after(r); ref=r;}}
   applyGroups(); // kapalı bir gruba bırakılan sayfa gizlenir
   const order=ids(), sub=groupOf(row);
   if(order.join()===before&&sub===beforeGroup&&group.length===1)return;
   const token=reorderList.querySelector('input[name="__RequestVerificationToken"]')?.value;
   try{
    const head=(()=>{let el=row.previousElementSibling; while(el&&!el.matches('.note-group'))el=el.previousElementSibling; return el;})();
    if(head?.classList.contains('company-group')){
     // Projeler: başka firmanın grubuna bırakılan sayfalar o firmaya geçer (Firması olmayanlar: firma boşaltılır).
     if(sub!==beforeGroup||group.length>1){
      const company=head.dataset.company?+head.dataset.company:null;
      for(const r of group){
       const m=await fetch('/Notes/MoveTo',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token},body:JSON.stringify({id:+r.dataset.id,categoryId:+gcat,companyId:company})});
       if(!m.ok)throw new Error();
       const a=r.getAttribute('href'); if(a){const u=new URL(a,location.origin); if(company)u.searchParams.set('company',company); else u.searchParams.delete('company'); r.setAttribute('href',u.pathname+u.search);}
      }
      recount(); const st=document.querySelector('[data-status-text]'); if(st)st.textContent=`${group.length} sayfa ${head.querySelector('[data-group-toggle] span:last-child')?.textContent} firmasına taşındı.`;
     }
    }
    else if(reorderList.querySelector('.note-group')){
     const m=await fetch('/Subcategories/MoveMany',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token},body:JSON.stringify({ids:group.map(r=>+r.dataset.id),subcategoryId:sub?+sub:null})});
     if(!m.ok)throw new Error(); recount();
    }
    if(group.length>1){group.forEach(r=>r.classList.remove('picked')); showPicks(); const st=document.querySelector('[data-status-text]'); if(st)st.textContent=`${group.length} sayfa taşındı.`;}
    const r=await fetch('/Notes/Reorder',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token},body:JSON.stringify(order)});
    if(!r.ok)throw new Error();
   }catch{alert('Sıralama kaydedilemedi; sayfa yenilenecek.');location.reload();}
  });
 }
 // Fosforlu kalem: okunan notta metin (kod dahil) seçilince başlıktaki "✎ Vurgula" düğmesi açılır ve seçimin sonunda
 // aynı işi yapan küçük bir balon çıkar (Edge'in kendi seçim menüsü seçimin üstüne çıktığı için balon sağda/altta durur).
 // Kısayol: seçim varken H. Vurguya tıklayınca "Vurguyu kaldır". Konumlar sunucunun çizdiği data-seg (parça; -1 = ABAP kod
 // örneği alanı) ve data-o (işaretsiz metindeki konum) ile hesaplanır. Birden çok parçaya yayılan seçim parça parça kaydedilir.
 const markerBody=document.querySelector('[data-marker-note]');
 if(markerBody){
  const token=()=>document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  let current=null; // o anki seçimden çıkan iş (H kısayolu)
  // Renk balonu dosyanın sonundaki fosforlu kalem bölümünde: abapHL.show(konum, kaldırılabilir mi, renk => ...).
  const show=(rect,canRemove,ranges)=>window.abapHL?.show(rect,canRemove,color=>run({ranges,on:color!=null,color:color??undefined}));
  // (düğüm, ofset) → {seg, o}. Seçim sınırı parçanın kendisindeyse ofset çocuk sırasıdır.
  const pos=(node,off)=>{
   let el=node.nodeType===1?node:node.parentElement; if(!el)return null;
   if(el.matches('[data-seg]')){
    const kids=[...el.children]; if(off<kids.length)return {seg:el,o:+kids[off].dataset.o};
    return {seg:el,o:el.textContent.length};
   }
   el=el.closest('[data-o]'); if(!el||!markerBody.contains(el))return null;
   const r=document.createRange(); r.setStart(el,0); r.setEnd(node,off);
   return {seg:el.closest('[data-seg]'),o:+el.dataset.o+r.toString().length};
  };
  const fromSelection=()=>{
   const sel=getSelection(); if(!sel||sel.isCollapsed||sel.rangeCount===0)return null;
   // Seçim notun dışına taşsa da (fare sağdaki panele kadar sürüklenince) notun içindeki kısmı alınır.
   const range=sel.getRangeAt(0).cloneRange(); if(!range.intersectsNode(markerBody))return null;
   const inner=document.createRange(); inner.selectNodeContents(markerBody);
   if(range.compareBoundaryPoints(Range.START_TO_START,inner)<0)range.setStart(inner.startContainer,inner.startOffset);
   if(range.compareBoundaryPoints(Range.END_TO_END,inner)>0)range.setEnd(inner.endContainer,inner.endOffset);
   if(range.collapsed)return null;
   const segs=[...markerBody.querySelectorAll('[data-seg]')].filter(s=>range.intersectsNode(s));
   const a=pos(range.startContainer,range.startOffset), b=pos(range.endContainer,range.endOffset);
   const ranges=segs.map(s=>({seg:+s.dataset.seg,el:s,
    start:a&&a.seg===s?a.o:0,
    end:b&&b.seg===s?b.o:s.textContent.length})).filter(r=>r.end>r.start&&!/^\s*$/.test(r.el.textContent.slice(r.start,r.end)));
   if(!ranges.length)return null;
   const rects=[...range.getClientRects()].filter(r=>r.width>0);
   const hasMark=[...markerBody.querySelectorAll('mark.hl')].some(m=>range.intersectsNode(m));
   return {ranges:ranges.map(({el,...r})=>r),rect:rects.at(-1)||range.getBoundingClientRect(),hasMark};
  };
  const refresh=async()=>{
   const html=await (await fetch(location.href,{headers:{'X-Requested-With':'fetch'}})).text();
   const fresh=new DOMParser().parseFromString(html,'text/html').querySelector('[data-marker-note]');
   if(fresh){markerBody.innerHTML=fresh.innerHTML; markerBody.dataset.stamp=fresh.dataset.stamp;}
  };
  const run=async job=>{
   if(!job)return; window.abapHL?.hide(); getSelection()?.removeAllRanges(); current=null;
   try{
    for(const r of job.ranges){
     const res=await fetch('/Notes/Mark',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token()},
      body:JSON.stringify({id:+markerBody.dataset.markerNote,segment:r.seg,start:r.start,end:r.end,on:job.on,color:job.color,stamp:markerBody.dataset.stamp})});
     if(res.status===409){alert('Not bu arada değişmiş; sayfa yenileniyor.'); location.reload(); return;}
     if(!res.ok)throw new Error(res.status);
     markerBody.dataset.stamp=(await res.json()).stamp;
    }
    await refresh();
   }catch{alert('Vurgu kaydedilemedi.');}
  };
  document.addEventListener('selectionchange',()=>{const s=fromSelection(); current=s?{ranges:s.ranges,on:true,color:'yellow'}:null;});
  // Fareyle (ya da Shift+ok ile) metin seçilince renk balonu açılır.
  const onSelect=()=>{const s=fromSelection(); if(s)show(s.rect,s.hasMark,s.ranges);};
  document.addEventListener('mouseup',e=>{if(!e.target.closest?.('.hl-bubble,textarea'))setTimeout(onSelect,0);});
  document.addEventListener('keyup',e=>{if((e.shiftKey||e.key==='Shift'||(e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='a')&&!e.target.closest?.('input,textarea'))onSelect();});
  document.addEventListener('keydown',e=>{
   if((e.key==='h'||e.key==='H')&&!e.ctrlKey&&!e.altKey&&!e.metaKey&&current&&!e.target.closest?.('input,textarea,select,[contenteditable]')){e.preventDefault(); run(current);}
   // U: okurken seçili metnin altını çizer.
   if((e.key==='u'||e.key==='U')&&!e.ctrlKey&&!e.altKey&&!e.metaKey&&current&&!e.target.closest?.('input,textarea,select,[contenteditable]')){e.preventDefault(); run({...current,color:'underline'});}
  });
  markerBody.addEventListener('click',e=>{
   const m=e.target.closest('mark.hl'); if(!m||!getSelection().isCollapsed)return;
   const seg=m.closest('[data-seg]'), o=+m.dataset.o;
   show(m.getBoundingClientRect(),true,[{seg:+seg.dataset.seg,start:o,end:o+m.textContent.length}]);
  });

  // Resim boyutu: resmin üstündeki %25/%50/%75/%100/Asıl düğmeleri ya da sağ alt köşedeki tutamaç sürüklenerek.
  // Genişlik metin alanına göre yüzde olarak gövdeye yazılır ("[resim:3 50%]"); width null = resmin kendi boyu.
  const applyWidth=(fig,width)=>{
   fig.classList.toggle('sized',width!=null);
   fig.style.width=width!=null?width+'%':'';
   for(const b of fig.querySelectorAll('[data-img-size]'))b.setAttribute('aria-pressed',String(b.dataset.imgSize===''?width==null:width===+b.dataset.imgSize));
  };
  const saveWidth=async(fig,width,before)=>{
   try{
    const res=await fetch('/Notes/ImageSize',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token()},
     body:JSON.stringify({id:+markerBody.dataset.markerNote,order:+fig.dataset.imgOrder,width,stamp:markerBody.dataset.stamp})});
    if(res.status===409){alert('Not bu arada değişmiş; sayfa yenileniyor.'); location.reload(); return;}
    if(!res.ok)throw new Error(res.status);
    markerBody.dataset.stamp=(await res.json()).stamp;
   }catch{applyWidth(fig,before); alert('Resim boyutu kaydedilemedi.');}
  };
  const widthOf=fig=>fig.classList.contains('sized')?parseInt(fig.style.width):null;
  markerBody.addEventListener('click',e=>{
   const b=e.target.closest('[data-img-size]'); if(!b)return;
   const fig=b.closest('.note-figure'), before=widthOf(fig);
   const width=b.dataset.imgSize===''?null:+b.dataset.imgSize;
   if(width===before)return;
   applyWidth(fig,width); saveWidth(fig,width,before);
  });
  markerBody.addEventListener('pointerdown',e=>{
   const handle=e.target.closest('[data-img-resize]'); if(!handle||e.button!==0)return;
   e.preventDefault();
   const fig=handle.closest('.note-figure'), box=fig.parentElement.getBoundingClientRect(), before=widthOf(fig);
   const startX=e.clientX, startW=fig.getBoundingClientRect().width;
   let width=before;
   handle.setPointerCapture(e.pointerId); fig.classList.add('resizing');
   const move=ev=>{
    width=Math.round(Math.min(100,Math.max(10,(startW+ev.clientX-startX)/box.width*100)));
    applyWidth(fig,width); fig.dataset.size='%'+width;
   };
   const up=()=>{
    handle.removeEventListener('pointermove',move); handle.removeEventListener('pointerup',up); handle.removeEventListener('pointercancel',up);
    fig.classList.remove('resizing'); delete fig.dataset.size;
    if(width!==before)saveWidth(fig,width,before);
   };
   handle.addEventListener('pointermove',move); handle.addEventListener('pointerup',up); handle.addEventListener('pointercancel',up);
  });
 }
 // Arama sonucunda açılan notta aranan ifade işaretlenir ve ilk eşleşmeye kaydırılır.
 // İfade bir arada geçmiyorsa kelimeler ayrı ayrı işaretlenir.
 const docBody=document.querySelector('.doc-body[data-highlight]');
 const query=docBody?.dataset.highlight.trim();
 if(query){
  // Sunucudaki aramayla aynı: İ/I/ı/i birbirinin yerine geçer.
  const esc=s=>s.replace(/[.*+?^${}()|[\]\\]/g,'\\$&').replace(/[iİIı]/g,'[iİIı]');
  // Joker (* ve +): sunucudaki TextMatch.Pattern ile aynı kural; eşleşen sözcüğün tamamı boyanır.
  const W='[\\p{L}\\p{N}_/]';
  const rxOf=t=>/[*+]/.test(t)
   ?`(?<!${W})`+[...t].map(c=>c==='*'?W+'*?':c==='+'?W:esc(c)).join('')+(t.endsWith('*')?W+'*':`(?!${W})`)
   :esc(t);
  const mark=pattern=>{
   const rx=new RegExp(pattern,'giu'), nodes=[], walker=document.createTreeWalker(docBody,NodeFilter.SHOW_TEXT);
   while(walker.nextNode()){rx.lastIndex=0; if(rx.test(walker.currentNode.nodeValue))nodes.push(walker.currentNode);}
   for(const node of nodes){
    const frag=document.createDocumentFragment(); let last=0; const text=node.nodeValue; rx.lastIndex=0;
    for(let m;(m=rx.exec(text));){
     if(!m[0].length){rx.lastIndex++;continue;}
     frag.append(text.slice(last,m.index)); const el=document.createElement('mark'); el.className='hl'; el.textContent=m[0]; frag.append(el); last=m.index+m[0].length;
    }
    frag.append(text.slice(last)); node.replaceWith(frag);
   }
   return nodes.length>0;
  };
  if(/[^*+\s]/.test(query)&&!mark(rxOf(query))){const words=query.split(/\s+/).filter(w=>w.length>1&&/[^*+]/.test(w)); if(words.length)mark(words.map(rxOf).join('|'));}
  docBody.querySelector('mark.hl')?.scrollIntoView({block:'center'});
 }
 // Firma alanı sadece Projeler kategorisi seçiliyken gösterilir.
 const categorySelect=document.querySelector('#CategoryId'), companyField=document.querySelector('#companyField');
 if(categorySelect&&companyField){
  const sync=()=>{companyField.hidden=categorySelect.value!==categorySelect.dataset.projectsId;};
  categorySelect.addEventListener('change',sync); sync();
 }
 // Alt kategori seçimi: sadece seçili kategorinin alt kategorileri görünür; hiç yoksa alan gizlenir.
 // Alt kategoriler ekranı: sağdaki notlar soldaki alt kategorinin (ya da Genel'in) üstüne sürüklenip bırakılınca
 // (ya da seçim kutusundan seçilince) hemen o alt kategoriye kaydedilir; sayılar canlı güncellenir.
 // Çoklu seçim: satıra tıkla (kutucuk işaretlenir), Shift+tık aralık seçer, Esc seçimi kaldırır; seçili bir satır
 // sürüklenince seçili notların hepsi birlikte taşınır.
 // Alt kategori adları, yenisi ve silme ise yine "Kaydet" ile yazılır; kaydedilmeden çıkılırsa tarayıcı uyarır.
 // Sürüklerken kenara yaklaşınca otomatik kaydırma (orta hız): kenara ne kadar yakınsa o kadar hızlı, en çok ~12 px/kare.
 const dragScroll=(()=>{
  const EDGE=90, MAX=12; let raf=0, speed=0, box=window;
  const step=()=>{if(!speed){raf=0;return;} if(box===window)scrollBy(0,speed); else box.scrollTop+=speed; raf=requestAnimationFrame(step);};
  return {
   update(container,y,top,bottom){
    box=container;
    const near=d=>Math.ceil(MAX*(1-Math.max(d,0)/EDGE));
    speed=bottom-y<EDGE?near(bottom-y):y-top<EDGE?-near(y-top):0;
    if(speed&&!raf)raf=requestAnimationFrame(step);
   },
   stop(){speed=0;}
  };
 })();
 const scForm=document.querySelector('.subcat-form');
 if(scForm){
  const rows=[...scForm.querySelectorAll('[data-note-row]')];
  const titleOf=r=>r.querySelector('.subcat-title')?.textContent.trim()??'';
  const sync=()=>{
   const n={};
   for(const r of rows){const sel=r.querySelector('select'); n[sel.value]=(n[sel.value]||0)+1;}
   scForm.querySelectorAll('[data-sub-count]').forEach(c=>{c.textContent=n[c.dataset.subCount]||0;});
  };
  const status=document.querySelector('[data-status-text]');
  const say=(text,type)=>{if(status){status.textContent=text; status.closest('[role=status]')?.setAttribute('data-type',type);}};
  const token=scForm.querySelector('input[name="__RequestVerificationToken"]').value;

  // ----- seçim -----
  const info=scForm.querySelector('[data-pick-info]');
  const picked=()=>rows.filter(r=>r.classList.contains('picked'));
  const setPick=(r,on)=>{r.classList.toggle('picked',on); r.querySelector('[data-pick]').checked=on;};
  const showInfo=()=>{const n=picked().length; if(!info)return; info.hidden=n===0; info.querySelector('[data-pick-count]').textContent=n;};
  const clearPicks=()=>{rows.forEach(r=>setPick(r,false)); showInfo();};
  let last=null;
  scForm.addEventListener('click',e=>{
   if(e.target.closest('[data-pick-clear]')){clearPicks(); return;}
   const row=e.target.closest('[data-note-row]'); if(!row||e.target.closest('select'))return;
   const box=e.target.closest('[data-pick]');
   if(e.shiftKey&&last&&last!==row){
    const a=rows.indexOf(last), b=rows.indexOf(row);
    for(let i=Math.min(a,b);i<=Math.max(a,b);i++)setPick(rows[i],true);
    getSelection()?.removeAllRanges();
   } else setPick(row,box?box.checked:!row.classList.contains('picked'));
   last=row; showInfo();
  });
  document.addEventListener('keydown',e=>{if(e.key==='Escape'&&picked().length&&!e.target.closest?.('input[type="text"],input:not([type]),textarea'))clearPicks();});

  // ----- kayıt -----
  // Notları seçilen alt kategoriye tek istekte kaydeder; olmazsa seçimleri eski hâline döner.
  const place=async(group,value)=>{
   const moving=[];
   for(const row of group){
    const sel=row.querySelector('select'), before=[...sel.options].find(o=>o.defaultSelected)??sel.options[0];
    sel.value=value;
    if(sel.selectedOptions[0]!==before)moving.push({row,sel,before,opt:sel.selectedOptions[0]});
   }
   if(!moving.length)return;
   sync(); moving.forEach(m=>m.row.classList.add('changed'));
   const name=moving[0].opt.textContent.trim();
   try{
    const res=await fetch('/Subcategories/MoveMany',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token},
     body:JSON.stringify({ids:moving.map(m=>+m.row.querySelector('input[name="noteId"]').value),subcategoryId:value?+value.slice(3):null})});
    if(!res.ok)throw new Error(res.status);
    for(const m of moving){m.before.defaultSelected=false; m.opt.defaultSelected=true;}
    say(moving.length===1?`"${titleOf(moving[0].row)}" → ${name} kaydedildi.`:`${moving.length} not → ${name} kaydedildi.`,'S');
    setTimeout(()=>moving.forEach(m=>m.row.classList.remove('changed')),900);
   }catch{
    for(const m of moving){m.sel.value=m.before.value; m.row.classList.remove('changed');}
    sync(); say('Kaydedilemedi; tekrar dene.','E');
   }
  };

  // Kaydedilmemiş ad değişikliği / yeni alt kategori / silme işareti varken sayfadan çıkılırsa uyar.
  const dirty=()=>[...scForm.querySelectorAll('input[name="subName"],input[name="newName"]')].some(i=>i.value!==i.defaultValue)
   ||[...scForm.querySelectorAll('input[name="subDelete"]')].some(c=>c.checked);
  let submitting=false;
  scForm.addEventListener('submit',()=>{submitting=true;});
  addEventListener('beforeunload',e=>{if(!submitting&&dirty()){e.preventDefault(); e.returnValue='';}});

  // ----- sürükle-bırak -----
  let dragging=null;
  const clear=()=>scForm.querySelectorAll('.drop-over').forEach(x=>x.classList.remove('drop-over'));
  scForm.addEventListener('dragstart',e=>{
   const row=e.target.closest?.('[data-note-row]'); if(!row)return;
   // Seçili olmayan satır sürüklenirse sadece o taşınır (seçim bozulmaz).
   dragging=row.classList.contains('picked')?picked():[row];
   dragging.forEach(r=>r.classList.add('dragging')); scForm.classList.add('is-dragging');
   e.dataTransfer.effectAllowed='move'; e.dataTransfer.setData('text/plain',dragging.map(titleOf).join('\n'));
   if(dragging.length>1){
    const ghost=document.createElement('div'); ghost.className='subcat-ghost'; ghost.textContent=`${dragging.length} not`;
    document.body.append(ghost); e.dataTransfer.setDragImage(ghost,16,16); setTimeout(()=>ghost.remove(),0);
   }
  });
  scForm.addEventListener('dragend',()=>{dragging?.forEach(r=>r.classList.remove('dragging')); dragging=null; scForm.classList.remove('is-dragging'); clear(); dragScroll.stop();});
  // Sayfa kaydırması: üstte başlık çubuğunun, altta Kaydet çubuğunun hizasına yaklaşınca.
  document.addEventListener('dragover',e=>{
   if(!dragging)return;
   const top=document.querySelector('header')?.getBoundingClientRect().bottom??0;
   const bottom=scForm.querySelector('.subcat-actions')?.getBoundingClientRect().top??innerHeight;
   dragScroll.update(window,e.clientY,top,Math.min(bottom,innerHeight));
  });
  document.addEventListener('drop',()=>dragScroll.stop());
  scForm.addEventListener('dragover',e=>{
   const t=dragging&&e.target.closest?.('[data-drop-sub]'); if(!t)return;
   e.preventDefault(); e.dataTransfer.dropEffect='move';
   if(!t.classList.contains('drop-over')){clear(); t.classList.add('drop-over');}
  });
  scForm.addEventListener('dragleave',e=>{const t=e.target.closest?.('[data-drop-sub]'); if(t&&!t.contains(e.relatedTarget))t.classList.remove('drop-over');});
  scForm.addEventListener('drop',e=>{
   const t=dragging&&e.target.closest?.('[data-drop-sub]'); if(!t)return;
   e.preventDefault(); clear();
   const group=dragging; place(group,t.dataset.dropSub); if(group.length>1)clearPicks();
  });
  scForm.addEventListener('change',e=>{
   if(e.target.closest('[data-pick]'))return;
   const row=e.target.closest('[data-note-row]'); if(row&&e.target.matches('select'))place([row],e.target.value);
  });
 }
 const subField=document.querySelector('[data-subcategory-field]');
 if(categorySelect&&subField){
  const subSelect=subField.querySelector('select');
  const syncSubs=()=>{
   let any=false;
   for(const o of subSelect.options){ if(!o.dataset.category)continue; const show=o.dataset.category===categorySelect.value; o.hidden=!show; o.disabled=!show; any||=show; }
   if(subSelect.selectedOptions[0]?.disabled)subSelect.value='';
   subField.hidden=!any;
  };
  categorySelect.addEventListener('change',syncSubs); syncSubs();
 }
 // Nota resim ekleme: "Resim ekle" ile seç, açıklama kutusuna yapıştır (Ctrl+V) veya sürükle-bırak.
 // Her resim formdaki dosya alanına "yeni-<no>.<uzantı>" adıyla eklenir ve imlecin yerine "[yeni-resim:<no>]" satırı yazılır;
 // sunucu kaydederken bu satırı "[resim:N]" yapar. Önizlemedeki × resmi ve satırını kaldırır.
 for(const tools of document.querySelectorAll('[data-image-tools]')){
  const form=tools.closest('form'), input=tools.querySelector('[data-image-input]'), previews=tools.querySelector('[data-image-previews]');
  const area=form?.querySelector('textarea[name="Body"]'); if(!form||!input||!area)continue;
  // Açıklama kutusu blok düzenleyicidir: resim satırı imlecin olduğu (son kullanılan) yazı kutusuna girer.
  const editor=bodyEditor(area), body=editor.root;
  const files=new DataTransfer(); let next=1;
  const ext={'image/png':'png','image/jpeg':'jpg','image/gif':'gif','image/webp':'webp','image/bmp':'bmp'};
  const insertLine=text=>{
   const t=editor.textArea();
   const s=t.selectionStart??t.value.length, e=t.selectionEnd??s, v=t.value;
   const pre=v.slice(0,s), post=v.slice(e);
   const line=(pre&&!pre.endsWith('\n')?'\n':'')+text+(post.startsWith('\n')?'':'\n');
   t.value=pre+line+post; const pos=pre.length+line.length; t.focus(); t.setSelectionRange(pos,pos);
   t.dispatchEvent(new Event('input',{bubbles:true}));
  };
  const add=file=>{
   if(!ext[file.type]){alert(file.name+': sadece PNG, JPEG, GIF, WEBP veya BMP resim eklenebilir.');return;}
   if(file.size>10*1024*1024){alert(file.name+': resim 10 MB\'tan büyük olamaz.');return;}
   const no=next++, token='[yeni-resim:'+no+']';
   const named=new File([file],'yeni-'+no+'.'+ext[file.type],{type:file.type});
   files.items.add(named); input.files=files.files; insertLine(token);
   const thumb=document.createElement('div'); thumb.className='image-thumb';
   const img=document.createElement('img'); img.src=URL.createObjectURL(file); img.alt='Yeni resim '+no;
   const remove=document.createElement('button'); remove.type='button'; remove.className='image-remove'; remove.textContent='×'; remove.title='Resmi kaldır';
   const label=document.createElement('span'); label.textContent=token;
   remove.addEventListener('click',()=>{
    const i=[...files.files].findIndex(f=>f.name===named.name); if(i>=0)files.items.remove(i); input.files=files.files;
    area.value=area.value.replace(new RegExp('^[ \\t]*'+token.replace(/[[\]]/g,'\\$&')+'[ \\t]*\\n?','m'),''); editor.load(area.value);
    URL.revokeObjectURL(img.src); thumb.remove();
   });
   thumb.append(img,remove,label); previews.append(thumb);
  };
  tools.querySelector('[data-image-pick]')?.addEventListener('click',()=>{
   // Seçim penceresi dosya alanını sıfırlar: ayrı bir geçici alan kullanılır, seçilenler listeye eklenir.
   const pick=document.createElement('input'); pick.type='file'; pick.accept=input.accept; pick.multiple=true;
   pick.addEventListener('change',()=>{for(const f of pick.files)add(f);}); pick.click();
  });
  body.addEventListener('paste',e=>{
   // Tablo (Gemini, web sayfası, Excel…): HTML'deki tablolar "| a | b |" satırlarına çevrilir, okurken tablo olarak görünür.
   // Panoda tablonun yanında resmi de olsa metin yapıştırılır (resim sadece pano yalnızca resimse eklenir).
   const html=e.clipboardData?.getData('text/html')||'';
   if(e.target.matches?.('.body-block')&&/<table[\s>]/i.test(html)){const text=htmlTablesToText(html); if(text){e.preventDefault(); insertText(e.target,text); editor.reparse(); return;}}
   const images=[...(e.clipboardData?.files||[])].filter(f=>f.type.startsWith('image/'));
   if(images.length===0||(e.clipboardData.getData('text/plain')||'').trim())return; e.preventDefault(); images.forEach(add);
  });
  body.addEventListener('dragover',e=>{if([...e.dataTransfer.items].some(i=>i.kind==='file'))e.preventDefault();});
  body.addEventListener('drop',e=>{
   const images=[...e.dataTransfer.files].filter(f=>f.type.startsWith('image/'));
   if(images.length===0)return; e.preventDefault(); if(e.target.matches?.('.body-block'))e.target.focus(); images.forEach(add);
  });
 }
 // Yapışkan notlar sütunu (sağda sabit): geniş ekranda açık/kapalı durumu hatırlanır;
 // dar ekranda kapalı başlar, 📌 ile içeriğin üstüne kayan panel olarak açılır (Esc kapatır).
 const dock=document.querySelector('[data-sticky-dock]');
 if(dock){
  const wide=matchMedia('(min-width: 1200px)'), root=document.documentElement;
  const isOpen=()=>wide.matches?root.dataset.dock!=='closed':dock.classList.contains('show');
  const sync=()=>{const open=isOpen(); dock.inert=!open; document.querySelectorAll('[data-dock-toggle]').forEach(b=>b.setAttribute('aria-expanded',open));};
  const toggle=()=>{
   if(wide.matches){
    const close=root.dataset.dock!=='closed';
    if(close)root.dataset.dock='closed'; else delete root.dataset.dock;
    try{localStorage.setItem('stickyDock',close?'closed':'open');}catch(e){}
   } else dock.classList.toggle('show');
   sync();
  };
  document.querySelectorAll('[data-dock-toggle]').forEach(b=>b.addEventListener('click',toggle));
  document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!wide.matches&&dock.classList.contains('show')){dock.classList.remove('show');sync();}});
  document.addEventListener('pointerdown',e=>{
   if(wide.matches||!dock.classList.contains('show')||dock.contains(e.target)||e.target.closest('[data-dock-toggle]'))return;
   dock.classList.remove('show'); sync();
  });
  wide.addEventListener('change',()=>{dock.classList.remove('show');sync();});
  // Sütun genişliği: sol kenar sürüklenir (220 px ile ekranın %60'ı arası), tarayıcıda hatırlanır; çift tık varsayılana döner,
  // klavyede ←/→ 16 px büyütür/küçültür.
  const grip=dock.querySelector('[data-dock-resize]');
  if(grip){
   const KEY='dockW', DEF=288, clamp=w=>Math.round(Math.max(220,Math.min(w,innerWidth*0.6,1200)));
   const setW=(w,save)=>{root.style.setProperty('--dock-w',clamp(w)+'px'); if(save)try{localStorage.setItem(KEY,clamp(w));}catch{}};
   const cur=()=>dock.getBoundingClientRect().width;
   grip.addEventListener('pointerdown',e=>{
    if(e.button!==0)return; e.preventDefault(); try{grip.setPointerCapture(e.pointerId);}catch{}
    // Sütun soldayken genişlik sağ kenardan, sağdayken sol kenardan çekilir.
    const startX=e.clientX, startW=cur(), sign=root.dataset.dockSide==='left'?-1:1; root.classList.add('dock-resizing');
    const move=ev=>setW(startW+sign*(startX-ev.clientX),false);
    const up=ev=>{grip.removeEventListener('pointermove',move); grip.removeEventListener('pointerup',up); grip.removeEventListener('pointercancel',up);
     root.classList.remove('dock-resizing'); setW(startW+sign*(startX-ev.clientX),true);};
    grip.addEventListener('pointermove',move); grip.addEventListener('pointerup',up); grip.addEventListener('pointercancel',up);
   });
   grip.addEventListener('dblclick',()=>{root.style.removeProperty('--dock-w'); try{localStorage.removeItem(KEY);}catch{}});
   grip.addEventListener('keydown',e=>{
    if(e.key!=='ArrowLeft'&&e.key!=='ArrowRight')return; e.preventDefault();
    const grow=(e.key==='ArrowLeft')!==(root.dataset.dockSide==='left');
    setW(cur()+(grow?16:-16),true);
   });
   // Pencere daralınca kayıtlı genişlik ekrana sığdırılır.
   addEventListener('resize',()=>{const w=parseFloat(root.style.getPropertyValue('--dock-w')); if(w&&w>clamp(w))setW(w,false);});
  }
  // ⇄: sütun sağ ↔ sol (tarayıcıda hatırlanır).
  dock.querySelector('[data-dock-side]')?.addEventListener('click',()=>{
   const left=root.dataset.dockSide!=='left';
   if(left)root.dataset.dockSide='left'; else delete root.dataset.dockSide;
   try{localStorage.setItem('dockSide',left?'left':'right');}catch{}
  });
  sync();
 }
 // Yapışkan notlar: yazdıkça (0,7 sn sonra) kaydeder; renk, ✓ tamamlandı, × sil, ⠿ ile sürükleyip sıralama.
 const board=document.querySelector('[data-sticky-board]');
 if(board){
  const token=document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  const empty=document.querySelector('[data-sticky-empty]'), template=document.querySelector('[data-sticky-template]');
  const post=(action,data,keepalive=false)=>fetch('/Sticky/'+action,{method:'POST',keepalive,headers:{'Content-Type':'application/json','RequestVerificationToken':token},body:JSON.stringify(data)})
   .then(r=>{if(!r.ok)throw new Error(r.status);return r;});
  const pending=new Map(); // id -> {timer, card}
  const status=(card,text)=>{const s=card.querySelector('[data-status]'); if(s)s.textContent=text;};
  const fit=t=>{t.style.height='auto';t.style.height=t.scrollHeight+'px';};
  const counter=document.querySelector('[data-sticky-count]');
  const refreshEmpty=()=>{empty.hidden=board.children.length>0; if(counter)counter.textContent=board.querySelectorAll('.sticky:not(.done)').length;};
  const saveText=(card,keepalive=false)=>{
   const id=+card.dataset.id, p=pending.get(id); if(p){clearTimeout(p);pending.delete(id);}
   status(card,'Kaydediliyor…');
   return post('Update',{id,text:card.querySelector('textarea').value},keepalive)
    .then(()=>status(card,'Kaydedildi')).catch(()=>status(card,'⚠ Kaydedilemedi'));
  };
  // Resimler: her biri ayrı yüklenir; karttaki küçük resme tıklayınca büyük açılır.
  const imageTypes=['image/png','image/jpeg','image/gif','image/webp','image/bmp'];
  const imageFiles=list=>[...(list||[])].filter(f=>f.type.startsWith('image/'));
  const wireImage=(card,fig)=>fig.querySelector('[data-image-remove]').addEventListener('click',async()=>{
   if(!confirm('Bu resim silinsin mi?'))return;
   try{await post('DeleteImage',{id:+fig.dataset.imageId}); fig.remove();}catch{status(card,'⚠ Resim silinemedi');}
  });
  const addImage=(card,id)=>{
   const fig=document.createElement('figure'); fig.className='sticky-image'; fig.dataset.imageId=id;
   const a=document.createElement('a'); a.href='/Sticky/Image/'+id; a.target='_blank'; a.rel='noopener'; a.title='Büyük aç';
   const img=document.createElement('img'); img.src=a.href; img.alt='Yapışkan not resmi'; a.append(img);
   const remove=document.createElement('button'); remove.type='button'; remove.dataset.imageRemove=''; remove.title='Resmi kaldır'; remove.setAttribute('aria-label','Resmi kaldır'); remove.textContent='×';
   fig.append(a,remove); card.querySelector('[data-images]').append(fig); wireImage(card,fig);
   card.querySelector('textarea').placeholder='Açıklama ekle…';
  };
  const uploadImages=async(card,files)=>{
   for(const file of files){
    if(!imageTypes.includes(file.type)){alert((file.name||'Resim')+': sadece PNG, JPEG, GIF, WEBP veya BMP eklenebilir.');continue;}
    if(file.size>10*1024*1024){alert((file.name||'Resim')+': resim 10 MB\'tan büyük olamaz.');continue;}
    status(card,'Resim yükleniyor…');
    const form=new FormData(); form.append('id',card.dataset.id); form.append('file',file,file.name||'resim.png');
    try{
     const r=await fetch('/Sticky/AddImage',{method:'POST',headers:{'RequestVerificationToken':token},body:form});
     if(!r.ok)throw new Error(r.status);
     addImage(card,(await r.json()).id); status(card,'Kaydedildi');
    }catch{status(card,'⚠ Resim eklenemedi');}
   }
  };
  const lastActive=except=>[...board.children].filter(c=>c!==except&&!c.classList.contains('done')).pop();
  const wire=card=>{
   const text=card.querySelector('textarea'); fit(text);
   text.addEventListener('input',()=>{
    fit(text); const id=+card.dataset.id; clearTimeout(pending.get(id));
    status(card,'Yazılıyor…'); pending.set(id,setTimeout(()=>saveText(card),700));
   });
   text.addEventListener('blur',()=>{if(pending.has(+card.dataset.id))saveText(card);});
   card.addEventListener('focusout',()=>setTimeout(()=>{
    if(!card.classList.contains('is-new')||card.contains(document.activeElement)||text.value.trim()||card.querySelector('[data-image-id]')||!card.isConnected)return;
    post('Delete',{id:+card.dataset.id}).then(()=>{card.classList.add('is-leaving'); setTimeout(()=>{card.remove(); refreshEmpty();},180);}).catch(()=>{});
   },250));
   // Renk: karttaki renk noktası altı renklik seçiciyi açar; seçince kapanır ve odak noktaya döner.
   const colorBtn=card.querySelector('[data-color-toggle]'), colors=card.querySelector('[data-colors]');
   const showColors=open=>{colors.hidden=!open; colorBtn.setAttribute('aria-expanded',open); if(open)(colors.querySelector('.on')||colors.querySelector('button')).focus();};
   colorBtn.addEventListener('click',()=>showColors(colors.hidden));
   colors.addEventListener('keydown',e=>{if(e.key==='Escape'){showColors(false);colorBtn.focus();}});
   for(const dot of card.querySelectorAll('[data-color]'))
    dot.addEventListener('click',()=>{
     const color=dot.dataset.color; card.className=card.className.replace(/\bc-\w+/,'c-'+color);
     card.querySelectorAll('[data-color]').forEach(d=>{d.classList.toggle('on',d===dot);d.setAttribute('aria-pressed',d===dot);});
     colorBtn.title='Renk: '+dot.title; colorBtn.setAttribute('aria-label','Rengi değiştir (şu an '+dot.title+')');
     showColors(false); colorBtn.focus();
     post('Update',{id:+card.dataset.id,color}).catch(()=>status(card,'⚠ Kaydedilemedi'));
    });
   card.querySelector('[data-done]').addEventListener('click',e=>{
    const done=!card.classList.contains('done'); card.classList.toggle('done',done);
    e.currentTarget.title=done?'Geri al':'Tamamlandı'; e.currentTarget.setAttribute('aria-pressed',done);
    // Tamamlanan sona, geri alınan tamamlanmamışların sonuna taşınır.
    if(done)board.append(card); else {const last=lastActive(card); last?last.after(card):board.prepend(card);}
    refreshEmpty();
    post('Update',{id:+card.dataset.id,done}).then(saveOrder).catch(()=>status(card,'⚠ Kaydedilemedi'));
   });
   card.querySelectorAll('[data-image-id]').forEach(fig=>wireImage(card,fig));
   // Panodan sadece resim gelirse (ekran görüntüsü gibi) resim eklenir; metin de varsa normal yapıştırılır.
   text.addEventListener('paste',e=>{
    const files=imageFiles(e.clipboardData?.files);
    if(files.length===0||e.clipboardData.getData('text/plain'))return;
    e.preventDefault(); uploadImages(card,files);
   });
   card.addEventListener('dragover',e=>{
    if(dragged||![...e.dataTransfer.items].some(i=>i.kind==='file'))return;
    e.preventDefault(); card.classList.add('drop-target');
   });
   card.addEventListener('dragleave',e=>{if(!card.contains(e.relatedTarget))card.classList.remove('drop-target');});
   card.addEventListener('drop',e=>{
    card.classList.remove('drop-target'); if(dragged)return;
    const files=imageFiles(e.dataTransfer.files); if(files.length===0)return;
    e.preventDefault(); e.stopPropagation(); uploadImages(card,files);
   });
   card.querySelector('[data-image-pick]').addEventListener('click',()=>{
    const pick=document.createElement('input'); pick.type='file'; pick.accept=imageTypes.join(','); pick.multiple=true;
    pick.addEventListener('change',()=>uploadImages(card,[...pick.files])); pick.click();
   });
   card.querySelector('[data-delete]').addEventListener('click',async()=>{
    if((text.value.trim()||card.querySelector('[data-image-id]'))&&!confirm('Bu not silinsin mi?'))return;
    try{
     await post('Delete',{id:+card.dataset.id}); clearTimeout(pending.get(+card.dataset.id)); pending.delete(+card.dataset.id);
     card.classList.add('is-leaving'); setTimeout(()=>{card.remove(); refreshEmpty();},matchMedia('(prefers-reduced-motion: reduce)').matches?0:180);
    }
    catch{status(card,'⚠ Silinemedi');}
   });
   // Sadece ⠿ tutamacından sürüklenir; böylece metin seçimi bozulmaz.
   const handle=card.querySelector('.sticky-handle');
   handle.addEventListener('pointerdown',()=>{card.draggable=true;});
   card.addEventListener('dragend',()=>{card.draggable=false;});
  };
  const saveOrder=()=>post('Reorder',[...board.children].map(c=>+c.dataset.id)).catch(()=>{});
  let dragged=null;
  board.addEventListener('dragstart',e=>{dragged=e.target.closest('.sticky'); if(!dragged)return; dragged.classList.add('dragging'); e.dataTransfer.effectAllowed='move'; e.dataTransfer.setData('text/plain',dragged.dataset.id);});
  board.addEventListener('dragover',e=>{
   if(!dragged)return; e.preventDefault();
   const over=e.target.closest('.sticky'); if(!over||over===dragged)return;
   const box=over.getBoundingClientRect();
   over.parentNode.insertBefore(dragged,e.clientY<box.top+box.height/2?over:over.nextSibling);
  });
  board.addEventListener('drop',e=>e.preventDefault());
  board.addEventListener('dragend',()=>{if(!dragged)return; dragged.classList.remove('dragging'); dragged=null; saveOrder();});
  board.querySelectorAll('.sticky').forEach(wire);
  document.querySelector('[data-sticky-add]')?.addEventListener('click',async()=>{
   try{
    const r=await post('Create',{id:0}); const {id,date}=await r.json();
    const card=template.content.firstElementChild.cloneNode(true);
    card.dataset.id=id; status(card,date); card.classList.add('is-new'); board.prepend(card); wire(card); refreshEmpty();
    card.querySelector('textarea').focus();
   }catch{alert('Not eklenemedi.');}
  });
  // Sayfadan çıkarken bekleyen kayıtlar gönderilir.
  addEventListener('pagehide',()=>{for(const id of [...pending.keys()]){const card=board.querySelector(`[data-id="${id}"]`); if(card)saveText(card,true);}});
 }
 // data-confirm taşıyan formlar göndermeden önce onay ister (ör. kod pratiğinde sıfırdan başlama).
 for(const form of document.querySelectorAll('form[data-confirm]'))
  form.addEventListener('submit',e=>{if(form.dataset.confirm&&!confirm(form.dataset.confirm))e.preventDefault();});
});
// Nota özel ipuçları (_Tips): "+" yeni kart açar; yazdıkça kaydedilir, boş kart odaktan çıkınca silinir.
document.addEventListener('DOMContentLoaded',()=>{
 const box=document.querySelector('[data-tips]'); if(!box)return;
 const noteId=+box.dataset.tips, list=box.querySelector('[data-tips-list]'), empty=box.querySelector('[data-tips-empty]');
 const count=box.querySelector('[data-tips-count]'), template=box.querySelector('[data-tip-template]');
 const token=document.querySelector('input[name="__RequestVerificationToken"]')?.value;
 const post=(action,data,keepalive=false)=>fetch('/Notes/'+action,{method:'POST',keepalive,headers:{'Content-Type':'application/json','RequestVerificationToken':token},body:JSON.stringify(data)})
  .then(r=>{if(!r.ok)throw new Error(r.status);return r;});
 const fit=t=>{t.style.height='auto';t.style.height=t.scrollHeight+'px';};
 const refresh=()=>{const n=list.children.length; count.textContent=n; empty.hidden=n>0;};
 const status=(card,text)=>{card.querySelector('[data-tip-status]').textContent=text;};
 const timers=new Map();
 // Yeni kart: ilk yazışta sunucuda oluşturulur (id gelene kadar diğer kayıtlar bekler).
 const ensure=card=>card.dataset.tipId?Promise.resolve(+card.dataset.tipId)
  :(card._creating??=post('TipAdd',{noteId,text:''}).then(r=>r.json()).then(j=>{card.dataset.tipId=j.id;return j.id;}));
 const save=(card,keepalive=false)=>{
  clearTimeout(timers.get(card)); timers.delete(card);
  const text=card.querySelector('textarea').value;
  status(card,'Kaydediliyor…');
  return ensure(card).then(id=>post('TipUpdate',{id,noteId,text},keepalive)).then(()=>status(card,'Kaydedildi')).catch(()=>status(card,'Kaydedilemedi!'));
 };
 const remove=card=>{
  clearTimeout(timers.get(card)); timers.delete(card);
  const id=card.dataset.tipId; card.remove(); refresh();
  if(id)post('TipDelete',{id:+id,noteId}).catch(()=>alert('İpucu silinemedi; sayfayı yenileyip tekrar dene.'));
  else card._creating?.then(nid=>post('TipDelete',{id:nid,noteId}));
 };
 const wire=card=>{
  const t=card.querySelector('textarea'); fit(t);
  t.addEventListener('input',()=>{fit(t); status(card,''); clearTimeout(timers.get(card)); timers.set(card,setTimeout(()=>save(card),700));});
  t.addEventListener('blur',()=>{
   if(!t.value.trim()){remove(card);return;}
   if(timers.has(card))save(card);
  });
  t.addEventListener('keydown',e=>{if(e.key==='Escape')t.blur();});
  card.querySelector('[data-tip-delete]').addEventListener('mousedown',e=>e.preventDefault());
  card.querySelector('[data-tip-delete]').addEventListener('click',()=>{
   if(t.value.trim()&&!confirm('Bu ipucu silinsin mi?'))return;
   remove(card);
  });
 };
 list.querySelectorAll('.tip-card').forEach(wire);
 box.querySelector('[data-tip-add]').addEventListener('click',()=>{
  const card=template.content.firstElementChild.cloneNode(true);
  list.append(card); wire(card); refresh();
  card.querySelector('textarea').focus();
 });
 // Kısayollar (notunkilerden önce yakalanır): ipucundayken Ctrl+S hemen kaydeder ve düzenlemeden çıkar;
 // fare ipuçları sütunundayken Ctrl+D üzerindeki ipucunu (yoksa sonuncuyu, hiç yoksa yenisini) düzenlemeye açar.
 let hovered=null, overBox=false;
 box.addEventListener('mouseover',e=>{overBox=true; hovered=e.target.closest('.tip-card');});
 box.addEventListener('mouseleave',()=>{overBox=false; hovered=null;});
 const editTip=card=>{const t=card.querySelector('textarea'); t.focus(); t.setSelectionRange(t.value.length,t.value.length);};
 document.addEventListener('keydown',e=>{
  if(!(e.ctrlKey||e.metaKey)||e.altKey||e.shiftKey)return;
  const key=e.key.toLowerCase(), card=e.target.closest?.('.tip-card');
  if(key==='s'&&card&&box.contains(card)){
   e.preventDefault(); e.stopPropagation();
   const t=card.querySelector('textarea');
   if(t.value.trim())save(card);
   t.blur();
  }else if(key==='d'&&(card&&box.contains(card)||overBox&&!e.target.closest?.('input,textarea,select'))){
   e.preventDefault(); e.stopPropagation();
   if(card)return; // zaten düzenleniyor
   const target=hovered??list.lastElementChild;
   if(target)editTip(target); else box.querySelector('[data-tip-add]').click();
  }
 },true);
 // Sayfadan ayrılırken bekleyen kayıtlar gönderilir.
 addEventListener('pagehide',()=>{for(const card of [...timers.keys()])if(card.dataset.tipId)save(card,true);});
});

// ---------- Fosforlu kalem (sarı ⟦ ⟧ / kırmızı ⟪ ⟫) ----------
// Metin fareyle seçilince renk balonu açılır: not okuma ekranı (yukarıda, sunucuya kaydeder), not düzenleme kutuları,
// yapışkan notlar ve ipuçları. Kutularda işaretler metne yazılır; kutunun arkasındaki ayna (hl-mirror) vurguyu renkli gösterir,
// işaret karakterleri görünmez (yine de metindedir; Ctrl+Z ile geri alınır).
document.addEventListener('DOMContentLoaded',()=>{
 const COLOR={'⟦':1,'⟪':2,'⟬':3}, CLOSE={1:'⟧',2:'⟫',3:'⟭'}, OPEN={1:'⟦',2:'⟪',3:'⟬'};
 const FIELDS='.body-block,textarea[name="Code"],.sticky textarea,.tip-card textarea';
 // Balon
 const bubble=document.createElement('div');
 bubble.className='hl-bubble'; bubble.hidden=true; bubble.setAttribute('role','toolbar'); bubble.setAttribute('aria-label','Vurgula');
 bubble.innerHTML='<button type="button" data-hl-color="yellow" title="Sarı vurgu"><i class="hl-dot" aria-hidden="true"></i>Sarı</button>'+
  '<button type="button" data-hl-color="red" title="Kırmızı vurgu"><i class="hl-dot red" aria-hidden="true"></i>Kırmızı</button>'+
  '<button type="button" data-hl-color="underline" title="Altını çiz (Ctrl+U; okurken U)"><u class="hl-u-icon" aria-hidden="true">A</u>Altı çizili</button>'+
  '<button type="button" data-hl-color="" data-hl-remove title="Vurguyu kaldır"><span aria-hidden="true">⌫</span> Kaldır</button>';
 document.body.append(bubble);
 let action=null;
 const hide=()=>{bubble.hidden=true; action=null;};
 // Balon seçimin son satırının sağına; sığmazsa altına (ya da üstüne) konur.
 const show=(rect,canRemove,fn)=>{
  action=fn; bubble.querySelector('[data-hl-remove]').hidden=!canRemove; bubble.hidden=false;
  const w=bubble.offsetWidth, h=bubble.offsetHeight;
  let x=rect.right+8, y=rect.top+rect.height/2-h/2;
  if(x+w>innerWidth-8){x=Math.max(8,Math.min(rect.right-w,innerWidth-w-8)); y=rect.bottom+8;}
  if(y+h>innerHeight-8)y=rect.top-h-8;
  bubble.style.left=x+'px'; bubble.style.top=Math.max(8,y)+'px';
 };
 bubble.addEventListener('mousedown',e=>e.preventDefault()); // seçim kaybolmasın
 bubble.addEventListener('click',e=>{const b=e.target.closest('button'); if(!b||!action)return; const fn=action; hide(); fn(b.dataset.hlColor||null);});
 document.addEventListener('mousedown',e=>{if(!e.target.closest?.('.hl-bubble'))hide();});
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!bubble.hidden)hide();});
 addEventListener('scroll',hide,{passive:true,capture:true});

 // Ham metin ↔ (işaretsiz metin, renk maskesi). map[i]: ham metinde i. konumdan önceki işaretsiz karakter sayısı.
 const parse=v=>{
  let plain='', mask=[], map=[], i=0;
  while(i<v.length){
   const c=COLOR[v[i]], close=c?v.indexOf(CLOSE[c],i+1):-1;
   if(c&&close>=0){
    map[i]=plain.length;
    for(let j=i+1;j<close;j++){map[j]=plain.length; plain+=v[j]; mask.push(c);}
    map[close]=plain.length; i=close+1; continue;
   }
   map[i]=plain.length; plain+=v[i]; mask.push(0); i++;
  }
  map[v.length]=plain.length;
  return {plain,mask,map};
 };
 const build=(plain,mask)=>{
  let out='', starts=[];
  for(let k=0;k<plain.length;k++){
   if(mask[k]&&(k===0||mask[k-1]!==mask[k]))out+=OPEN[mask[k]];
   starts[k]=out.length; out+=plain[k];
   if(mask[k]&&(k===plain.length-1||mask[k+1]!==mask[k]))out+=CLOSE[mask[k]];
  }
  starts[plain.length]=out.length;
  return {out,starts};
 };
 const selInfo=t=>{
  const {plain,mask,map}=parse(t.value);
  const a=map[t.selectionStart], b=map[t.selectionEnd];
  return {plain,mask,a,b,has:mask.slice(a,b).some(Boolean)};
 };
 // Kutudaki seçimi renklendirir (color null: vurguyu kaldırır). Değişiklik geri alınabilir ve input olayıyla kaydedilir.
 const markTextarea=(t,color)=>{
  let {plain,mask,a,b}=selInfo(t); if(a>=b)return;
  if(color){while(a<b&&/\s/.test(plain[a]))a++; while(b>a&&/\s/.test(plain[b-1]))b--; if(a>=b)return;}
  const value=color==='red'?2:color==='underline'?3:color?1:0;
  for(let k=a;k<b;k++)mask[k]=value;
  const {out,starts}=build(plain,mask);
  if(out===t.value)return;
  t.focus(); const top=t.scrollTop;
  t.setSelectionRange(0,t.value.length);
  // Odak kutuya geçemediyse (gizli panel) execCommand başka yere yazar; o durumda değer doğrudan konur.
  if(document.activeElement!==t||!document.execCommand('insertText',false,out)){t.value=out; t.dispatchEvent(new Event('input',{bubbles:true}));}
  t.setSelectionRange(starts[a],starts[b-1]+1); t.scrollTop=top;
 };
 window.abapHL={show,hide,markTextarea};

 // Kutularda seçim → balon (fare bırakılan yerin yanında; Shift+ok ile seçimde kutunun üstünde)
 document.addEventListener('mouseup',e=>{
  const t=e.target.closest?.(FIELDS); if(!t)return;
  setTimeout(()=>{
   if(document.activeElement!==t||t.selectionStart===t.selectionEnd)return;
   const r=t.getBoundingClientRect();
   const x=Math.min(Math.max(e.clientX,r.left),r.right), y=Math.min(Math.max(e.clientY,r.top),r.bottom);
   show(new DOMRect(x,y-10,0,20),selInfo(t).has,color=>markTextarea(t,color));
  },0);
 });
 // Shift+ok ya da Ctrl+A ile seçimde balon kutunun üstünde açılır.
 const selectAll=e=>(e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='a';
 document.addEventListener('keyup',e=>{
  const t=e.target.closest?.(FIELDS); if(!t||!(e.shiftKey||selectAll(e))||t.selectionStart===t.selectionEnd)return;
  const r=t.getBoundingClientRect();
  show(new DOMRect(r.left+r.width/2,r.top,0,24),selInfo(t).has,color=>markTextarea(t,color));
 });

 // Ayna: kutunun arkasında aynı yazı tipi ve kırılımla metni çizer; vurgular renkli, işaret karakterleri görünmez.
 const esc=s=>s.replace(/[&<>]/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;'}[c]));
 const renderMirror=(t,m)=>{
  const v=t.value; let html='', i=0, run='';
  while(i<v.length){
   const c=COLOR[v[i]], close=c?v.indexOf(CLOSE[c],i+1):-1;
   if(c&&close>=0){
    html+=esc(run); run='';
    html+=`<span class="hl-mk">${v[i]}</span><mark class="hl${c===2?' hl-red':c===3?' hl-u':''}">${esc(v.slice(i+1,close))}</mark><span class="hl-mk">${v[close]}</span>`;
    i=close+1; continue;
   }
   run+=v[i]; i++;
  }
  m.innerHTML=html+esc(run)+'\n ';
  m.scrollTop=t.scrollTop;
 };
 const PROPS=['fontFamily','fontSize','fontWeight','fontStyle','lineHeight','letterSpacing','wordSpacing','tabSize','textIndent','textTransform','textDecoration',
  'paddingTop','paddingRight','paddingBottom','paddingLeft','borderTopWidth','borderRightWidth','borderBottomWidth','borderLeftWidth','borderRadius','boxSizing'];
 const syncStyle=(t,m)=>{
  t.classList.remove('hl-on');
  const cs=getComputedStyle(t);
  for(const p of PROPS)m.style[p]=cs[p];
  m.style.color=cs.color; m.style.backgroundColor=cs.backgroundColor; m.style.opacity=cs.opacity;
  t.style.setProperty('--hl-caret',cs.color);
  t.classList.add('hl-on');
  const bars=t.offsetWidth-t.clientWidth-parseFloat(cs.borderLeftWidth)-parseFloat(cs.borderRightWidth);
  m.style.paddingRight=`calc(${cs.paddingRight} + ${Math.max(0,bars)}px)`;
  m.style.left=t.offsetLeft+'px'; m.style.top=t.offsetTop+'px';
  m.style.width=t.offsetWidth+'px'; m.style.height=t.offsetHeight+'px';
  m.scrollTop=t.scrollTop;
 };
 const ro=new ResizeObserver(entries=>{for(const en of entries){const t=en.target; if(t._hlMirror)syncStyle(t,t._hlMirror);}});
 const attach=t=>{
  if(t._hlMirror||!t.isConnected)return;
  // İşaret karakterleri sıfır genişlikli yazı tipiyle çizilir (site.css HLMarks): vurgulu metin içeri kaymaz, ayna aynı yazı tipini kopyalar.
  const ff=getComputedStyle(t).fontFamily; if(!ff.includes('HLMarks'))t.style.fontFamily='HLMarks, '+ff;
  const parent=t.parentElement; if(getComputedStyle(parent).position==='static')parent.style.position='relative';
  const m=document.createElement('div'); m.className='hl-mirror'; m.setAttribute('aria-hidden','true');
  parent.insertBefore(m,t); t._hlMirror=m; t.dataset.hlField='';
  syncStyle(t,m); renderMirror(t,m);
  t.addEventListener('input',()=>{renderMirror(t,m); requestAnimationFrame(()=>syncStyle(t,m));});
  t.addEventListener('scroll',()=>{m.scrollTop=t.scrollTop;});
  ro.observe(t);
 };
 const scan=root=>{if(root.matches?.(FIELDS))attach(root); for(const t of root.querySelectorAll?.(FIELDS)??[])attach(t);};
 scan(document);
 // Sonradan eklenen kartlar (yeni yapışkan not, yeni ipucu), tema ve yapışkan notun tamamlandı durumu değişince ayna yenilenir.
 new MutationObserver(list=>{for(const r of list)for(const n of r.addedNodes)if(n.nodeType===1&&!n.classList.contains('hl-mirror'))scan(n);}).observe(document.body,{childList:true,subtree:true});
 const resync=()=>document.querySelectorAll('textarea[data-hl-field]').forEach(t=>t._hlMirror&&syncStyle(t,t._hlMirror));
 window.abapHL.resync=resync;
 new MutationObserver(resync).observe(document.documentElement,{attributes:true,attributeFilter:['data-theme']});
 matchMedia('(prefers-color-scheme: dark)').addEventListener('change',resync);
 new MutationObserver(list=>{for(const r of list){const t=r.target.querySelector?.('textarea[data-hl-field]'); if(t)syncStyle(t,t._hlMirror);}})
  .observe(document.body,{attributes:true,attributeFilter:['class'],subtree:true});
 document.addEventListener('focusin',e=>{const t=e.target; if(t._hlMirror)renderMirror(t,t._hlMirror);});
});
// Kod pratiği (/Pratik/{no}): satır numaralı ABAP editörü. Yapıştırma ve sürükle-bırak kapalı (kod elle yazılsın).
// Tab/Shift+Tab girinti, Enter önceki satırın girintisini korur, Ctrl+Enter gönderir, Ctrl+S taslağı hemen kaydeder; yazdıkça taslak kaydedilir.
// Panodaki HTML'i not metnine çevirir: tablolar "| a | b |" + "|---|---|" satırları, geri kalanı düz metin (satır yapısı korunur).
// HTML bir belgeye ayrıştırılır (çalıştırılmaz); resim/stil/betik atılır, metin görünmeyen bir kutuda innerText ile okunur.
function htmlTablesToText(html){
 const doc=new DOMParser().parseFromString(html,'text/html');
 doc.querySelectorAll('script,style,link,meta,img,svg,iframe,object,video,audio,picture,source,button').forEach(n=>n.remove());
 const cell=c=>c.innerText!==undefined?c.textContent.replace(/\s+/g,' ').replace(/\|/g,'/').trim():'';
 for(const table of doc.querySelectorAll('table')){
  const rows=[...table.rows].map(r=>[...r.cells].map(cell));
  if(!rows.length){table.remove(); continue;}
  const cols=Math.max(...rows.map(r=>r.length));
  const line=r=>'| '+[...r,...Array(cols-r.length).fill('')].join(' | ')+' |';
  const md=[line(rows[0]),'|'+Array(cols).fill('---').join('|')+'|',...rows.slice(1).map(line)].join('\n');
  const pre=doc.createElement('pre'); pre.textContent='\n'+md+'\n'; table.replaceWith(pre);
 }
 const box=document.createElement('div');
 box.style.cssText='position:fixed;left:-99999px;top:0;width:800px;white-space:normal';
 box.append(...[...doc.body.childNodes].map(n=>document.importNode(n,true)));
 document.body.append(box);
 const text=box.innerText.replace(/\u00a0/g,' ').replace(/\n{3,}/g,'\n\n').trim();
 box.remove();
 return text;
}
// Metin kutusuna imlecin yerine metin yazar (geri al / Ctrl+Z çalışsın diye execCommand denenir).
function insertText(area,text){
 area.focus();
 if(!document.execCommand?.('insertText',false,text)){
  const s=area.selectionStart, e=area.selectionEnd;
  area.setRangeText(text,s,e,'end'); area.dispatchEvent(new Event('input',{bubbles:true}));
 }
}
document.addEventListener('DOMContentLoaded',()=>{
 // Puan: sürgü ve sayı kutusu birbirini takip eder.
 const mark=document.querySelector('[data-practice-mark]');
 if(mark){
  const range=mark.querySelector('[data-mark-range]'), num=mark.querySelector('[data-mark-number]');
  range.addEventListener('input',()=>{num.value=range.value;});
  num.addEventListener('input',()=>{if(num.value!=='')range.value=num.value;});
 }
 const ed=document.querySelector('[data-practice-editor]'); if(!ed)return;
 const form=ed.closest('form'), gutter=document.querySelector('[data-practice-gutter]'), status=document.querySelector('[data-practice-status]');
 const token=form.querySelector('input[name="__RequestVerificationToken"]')?.value, no=+ed.dataset.no;
 const IND='  ';
 const say=t=>{if(status)status.textContent=t;};
 const renderGutter=()=>{
  const n=ed.value.split('\n').length;
  if(gutter._n!==n){gutter._n=n; gutter.textContent=Array.from({length:n},(_,i)=>i+1).join('\n');}
  gutter.scrollTop=ed.scrollTop;
 };
 ed.addEventListener('scroll',()=>{gutter.scrollTop=ed.scrollTop;});
 renderGutter();
 // Taslak kaydı
 let timer=null, dirty=false;
 const save=(keepalive=false)=>{
  clearTimeout(timer); if(!dirty||ed.readOnly)return; dirty=false; say('Kaydediliyor…');
  fetch('/Pratik/Kaydet',{method:'POST',keepalive,headers:{'Content-Type':'application/json','RequestVerificationToken':token},body:JSON.stringify({no,code:ed.value})})
   .then(r=>{if(!r.ok)throw new Error(r.status); say('Taslak kaydedildi');}).catch(()=>{dirty=true; say('Kaydedilemedi, tekrar denenecek');});
 };
 const changed=()=>{renderGutter(); if(ed.readOnly)return; dirty=true; say('Yazılıyor…'); clearTimeout(timer); timer=setTimeout(save,1200);};
 ed.addEventListener('input',changed);
 addEventListener('pagehide',()=>save(true));
 form.addEventListener('submit',()=>{clearTimeout(timer); dirty=false;});
 // Yapıştırma / sürükle-bırak kapalı
 const block=e=>{if(ed.readOnly)return; e.preventDefault(); say('Yapıştırma kapalı: kodu kendin yaz ✍');};
 ed.addEventListener('paste',block); ed.addEventListener('drop',block);
 ed.addEventListener('dragover',e=>e.preventDefault());
 // Seçimi metinle değiştirir (Ctrl+Z ile geri alınabilsin diye execCommand).
 const insert=(text,selStart,selEnd)=>{
  ed.setSelectionRange(selStart,selEnd);
  if(!document.execCommand('insertText',false,text)){ed.setRangeText(text,selStart,selEnd,'end'); changed();}
 };
 const lineStart=pos=>ed.value.lastIndexOf('\n',pos-1)+1;
 ed.addEventListener('keydown',e=>{
  if((e.ctrlKey||e.metaKey)&&e.key==='Enter'){e.preventDefault(); if(!ed.readOnly)form.requestSubmit(); return;}
  if((e.ctrlKey||e.metaKey)&&!e.shiftKey&&!e.altKey&&e.key.toLowerCase()==='s'){e.preventDefault(); dirty=true; save(); return;}
  if(ed.readOnly)return;
  const s=ed.selectionStart, en=ed.selectionEnd, v=ed.value;
  if(e.key==='Tab'){
   e.preventDefault();
   const multi=v.slice(s,en).includes('\n');
   if(!e.shiftKey&&!multi){insert(IND,s,en); return;}
   // Birden fazla satır ya da Shift+Tab: seçili satırların hepsi girintilenir/geri alınır.
   const a=lineStart(s), b=en>s&&v[en-1]==='\n'?en-1:en;
   const lines=v.slice(a,b).split('\n');
   const out=lines.map(l=>e.shiftKey?l.replace(/^ {1,2}/,''):IND+l).join('\n');
   insert(out,a,b); ed.setSelectionRange(a,a+out.length); return;
  }
  if(e.key==='Enter'&&!e.shiftKey&&!e.altKey){
   e.preventDefault();
   const indent=v.slice(lineStart(s),s).match(/^ */)[0];
   insert('\n'+indent,s,en); return;
  }
 });
 if(!ed.readOnly){
  // İmleç kodun sonunda başlasın.
  ed.focus({preventScroll:true}); ed.setSelectionRange(ed.value.length,ed.value.length);
 }
});

// Açıklama kutusu (not gövdesi) blok düzenleyici: yazı kısımları ayrı metin kutularıdır (resim, vurgu, Ctrl+V aynı çalışır),
// "| a | b |" tabloları kutunun içinde gerçek tablo olarak durur ve hücreleri yerinde düzenlenir.
// Kaydedilen biçim değişmez: asıl (gizli) textarea[name=Body] her değişiklikte yazı + "| … |" satırlarıyla güncellenir.
// Tablo kuralı sunucudaki NoteBody.Parse ile aynı: kod bloğu dışında art arda "| … |" satırları, ikinci satır "|---|".
function bodyEditor(area){
 if(area._editor)return area._editor;
 const isRow=l=>/^\s*\|.*\|\s*$/.test(l), isSep=l=>/^\s*\|?(\s*:?-{3,}:?\s*\|)+\s*(:?-{3,}:?\s*)?\|?\s*$/.test(l);
 const cellsOf=l=>{let t=l.trim(); if(t.startsWith('|'))t=t.slice(1); if(t.endsWith('|'))t=t.slice(0,-1); return t.split('|').map(c=>c.trim());};
 const plainOnly=(()=>{const d=document.createElement('div'); try{d.contentEditable='plaintext-only'; return d.contentEditable==='plaintext-only';}catch{return false;}})();
 const root=document.createElement('div'); root.className='body-editor';
 area.hidden=true; area.after(root);
 let active=null, frame=0;

 const split=text=>{
  const out=[]; let buf=[], tbl=[], inCode=false, any=false;
  const pushText=()=>{out.push({text:buf.join('\n'),virtual:buf.length===0}); buf=[];};
  const endTable=()=>{
   if(!tbl.length)return;
   if(tbl.length>=2&&isSep(tbl[1])){pushText(); out.push({rows:tbl.filter(l=>!isSep(l)).map(cellsOf),widths:widthsOf(tbl[1])}); any=true;}
   else buf.push(...tbl);
   tbl=[];
  };
  for(const l of text.replace(/\r/g,'').split('\n')){
   if(!inCode&&isRow(l)){tbl.push(l); continue;}
   endTable();
   if(l.trimStart().startsWith('```'))inCode=!inCode;
   buf.push(l);
  }
  endTable(); pushText();
  if(!any)out[0].virtual=false;
  return out;
 };
 const hasTable=text=>split(text).some(p=>p.rows);
 const blocks=()=>[...root.children].filter(n=>n.matches('.body-block,.body-table'));
 const clean=s=>s.replace(/\s*\n\s*/g,' ').replace(/\|/g,'/').trim();
 const tableText=w=>{
  const rows=[...w.querySelectorAll('tr')].map(r=>[...r.cells].map(c=>clean(c.textContent)));
  const cols=Math.max(1,...rows.map(r=>r.length));
  const line=r=>'| '+[...r,...Array(cols-r.length).fill('')].join(' | ')+' |';
  // Sütun genişliği (%) ayraç satırındaki tire sayısıyla saklanır (en az 3); ayarlanmamışsa hepsi "---".
  const ws=(w.querySelector('table').dataset.widths||'').split(',').map(Number).filter(n=>n>0);
  const sep=ws.length===cols?ws.map(x=>'-'.repeat(Math.max(3,Math.round(x)))):Array(cols).fill('---');
  return [line(rows[0]||[]),'|'+sep.join('|')+'|',...rows.slice(1).map(line)].join('\n');
 };
 // Ayraç satırından genişlikler (%): tire sayıları farklıysa, yoksa null.
 const widthsOf=sep=>{
  const d=cellsOf(sep).map(c=>(c.match(/-/g)||[]).length);
  if(d.length<2||new Set(d).size<2)return null;
  const sum=d.reduce((a,b)=>a+b,0); return d.map(x=>x*100/sum);
 };
 const applyWidths=table=>{
  table.querySelector('colgroup')?.remove();
  const ws=(table.dataset.widths||'').split(',').map(Number).filter(n=>n>0);
  const cols=table.rows[0]?.cells.length||0;
  if(ws.length!==cols||!cols){delete table.dataset.widths; table.classList.remove('fixed'); return;}
  const cg=document.createElement('colgroup');
  for(const x of ws){const c=document.createElement('col'); c.style.width=x+'%'; cg.append(c);}
  table.prepend(cg); table.classList.add('fixed');
 };
 // Her bloğun kaydedilen metindeki başlangıcı (boş bırakılmış baş/son yazı kutusu metne girmez).
 const layout=()=>{
  const parts=[]; let pos=0;
  for(const b of blocks()){
   const text=b.matches('.body-block')?b.value:tableText(b);
   if(b.matches('.body-block')&&b.dataset.virtual!==undefined&&text===''){parts.push({b,start:pos,len:0,skip:true}); continue;}
   if(parts.some(p=>!p.skip))pos++;
   parts.push({b,start:pos,len:text.length,text}); pos+=text.length;
  }
  return parts;
 };
 const serialize=()=>layout().filter(p=>!p.skip).map(p=>p.text).join('\n');
 const resync=()=>{cancelAnimationFrame(frame); frame=requestAnimationFrame(()=>window.abapHL?.resync?.());};
 const sync=()=>{area.value=serialize(); resync();};
 const fit=t=>{t.style.height='0px'; t.style.height=t.scrollHeight+'px';};
 const fitAll=()=>{root.querySelectorAll('.body-block').forEach(fit); resync();};

 const makeText=(text,virtual)=>{
  const t=document.createElement('textarea'); t.className='body-block'; t.rows=1; t.value=text; t.spellcheck=area.spellcheck;
  if(virtual)t.dataset.virtual='';
  return t;
 };
 const cell=(head,text)=>{
  const c=document.createElement(head?'th':'td'); c.textContent=text;
  c.contentEditable=plainOnly?'plaintext-only':'true'; c.spellcheck=area.spellcheck;
  return c;
 };
 // İlk satır başlık (th), diğerleri td; satırlar aynı sayıda hücre.
 const normalize=table=>{
  const rows=[...table.rows], cols=Math.max(0,...rows.map(r=>r.cells.length));
  rows.forEach((r,i)=>{
   while(r.cells.length<cols)r.append(cell(i===0,''));
   for(const c of [...r.cells]){const head=i===0; if((c.tagName==='TH')!==head){const n=cell(head,c.textContent); c.replaceWith(n);}}
  });
 };
 const makeTable=(rows,widths)=>{
  const w=document.createElement('div'); w.className='body-table';
  const bar=document.createElement('div'); bar.className='body-table-bar'; bar.setAttribute('role','toolbar'); bar.setAttribute('aria-label','Tablo');
  bar.innerHTML='<button type="button" data-t="row">+ Satır</button><button type="button" data-t="col">+ Sütun</button>'+
   '<button type="button" data-t="delrow">− Satır</button><button type="button" data-t="delcol">− Sütun</button>'+
   '<button type="button" data-t="text" title="Tabloyu düz yazı satırlarına çevir">Yazıya çevir</button><button type="button" data-t="drop" class="danger" title="Tabloyu sil">Tabloyu sil</button>';
  const scroll=document.createElement('div'); scroll.className='doc-table-wrap';
  const table=document.createElement('table'); table.className='doc-table';
  const cols=Math.max(1,...rows.map(r=>r.length));
  rows.forEach((r,i)=>{const tr=table.insertRow(); for(let c=0;c<cols;c++)tr.append(cell(i===0,r[c]??''));});
  if(widths&&widths.length===cols){table.dataset.widths=widths.map(x=>x.toFixed(1)).join(','); applyWidths(table);}
  scroll.append(table); w.append(bar,scroll);
  return w;
 };
 const load=text=>{
  root.replaceChildren(...split(text).map(p=>p.rows?makeTable(p.rows,p.widths):makeText(p.text,p.virtual)));
  const texts=root.querySelectorAll('.body-block');
  texts.forEach(t=>t.placeholder='');
  if(texts.length===1)texts[0].placeholder=area.placeholder;
  else texts.forEach(t=>{if(t.dataset.virtual!==undefined)t.placeholder='Buraya yazabilirsin…';});
  sync(); requestAnimationFrame(fitAll);
 };
 // İmlecin kaydedilen metindeki yeri (tablodaysa tablonun başı).
 const offset=()=>{
  const now=document.activeElement, parts=layout();
  const b=now&&root.contains(now)&&now!==root?now:active&&root.contains(active)?active:null;
  if(!b)return area.value.length;
  const p=parts.find(p=>p.b===b||p.b.contains(b)); if(!p)return area.value.length;
  return p.b.matches('.body-block')?p.start+Math.min(p.b.selectionStart??0,p.len):p.start;
 };
 // Metindeki konuma imleci koyar; konum tablodaysa tablodan sonraki yazı kutusunun başına. Kutuyu ve kutu içi yüksekliği döner.
 const focusAt=pos=>{
  const parts=layout(); let target=null, local=0;
  for(const p of parts){
   if(!p.b.matches('.body-block'))continue;
   target=p.b; local=Math.max(0,Math.min(pos-p.start,p.b.value.length));
   if(pos<=p.start+p.len)break;
  }
  target??=root.querySelector('.body-block:last-of-type');
  if(!target)return null;
  target.focus({preventScroll:true}); target.setSelectionRange(local,local); active=target;
  // İmlecin kutu içindeki yüksekliği: metin imlece kadar kısaltılıp ölçülür.
  const full=target.value, h0=target.style.height; target.value=full.slice(0,local); target.style.height='0px';
  const y=target.scrollHeight; target.value=full; target.style.height=h0; target.setSelectionRange(local,local);
  return {el:target,y};
 };
 const reparse=()=>{const pos=offset(); load(serialize()); focusAt(pos);};
 // Yeni tablo: imlecin olduğu yazı kutusunu ikiye böler.
 const textArea=()=>document.activeElement?.matches?.('.body-block')&&root.contains(document.activeElement)?document.activeElement:active&&root.contains(active)&&active.matches('.body-block')?active:[...root.querySelectorAll('.body-block')].pop();

 root.addEventListener('focusin',e=>{if(e.target.matches('.body-block')||e.target.closest('.body-table'))active=e.target;});
 root.addEventListener('input',e=>{
  const t=e.target;
  if(t.matches('.body-block')){
   fit(t); sync();
   if(e.inputType==='insertFromPaste'&&hasTable(t.value))reparse();
  } else if(t.closest('.body-table')){sync();}
 });
 // Elle yazılan "| … |" tablosu kutudan çıkınca tabloya döner.
 // Odak kutunun dışına gittiyse orada kalır; düzenleyicinin başka bir yerine gittiyse imleç aynı yere konur.
 root.addEventListener('change',e=>{
  if(!e.target.matches('.body-block')||!hasTable(e.target.value))return;
  setTimeout(()=>{const inside=root.contains(document.activeElement), pos=inside?offset():0; load(serialize()); if(inside)focusAt(pos);},0);
 });
 // Hücre: Enter alttaki hücreye (son satırda yeni satır), Tab sonraki hücreye; yapıştırılan yazı tek satır olur.
 const moveTo=c=>{if(!c)return; c.focus(); const r=document.createRange(); r.selectNodeContents(c); r.collapse(false); const s=getSelection(); s.removeAllRanges(); s.addRange(r);};
 const addRow=(table,after)=>{const cols=table.rows[0]?.cells.length||1; const tr=table.insertRow(after?after.rowIndex+1:-1); for(let i=0;i<cols;i++)tr.append(cell(false,'')); normalize(table); return tr;};
 root.addEventListener('keydown',e=>{
  const c=e.target.closest?.('td,th'); if(!c)return;
  const tr=c.parentElement, table=tr.closest('table'), rows=[...table.rows], ri=tr.rowIndex, ci=c.cellIndex;
  if(e.key==='Enter'){
   e.preventDefault();
   const next=rows[ri+1]??addRow(table,tr); moveTo(next.cells[ci]); sync(); resync();
  } else if(e.key==='Tab'){
   const all=rows.flatMap(r=>[...r.cells]), i=all.indexOf(c);
   if(e.shiftKey){if(i>0){e.preventDefault(); moveTo(all[i-1]);}}
   else{e.preventDefault(); if(i<all.length-1)moveTo(all[i+1]); else{moveTo(addRow(table,tr).cells[0]); sync(); resync();}}
  } else if(e.key==='ArrowDown'&&ri===rows.length-1||e.key==='ArrowUp'&&ri===0){
   const w=c.closest('.body-table'), t=e.key==='ArrowDown'?w.nextElementSibling:w.previousElementSibling;
   const box=t?.matches?.('.body-block')?t:(e.key==='ArrowDown'?w.nextElementSibling?.nextElementSibling:null);
   if(box?.matches?.('.body-block')){e.preventDefault(); box.focus(); const p=e.key==='ArrowDown'?0:box.value.length; box.setSelectionRange(p,p);}
  }
 });
 root.addEventListener('paste',e=>{
  const c=e.target.closest?.('td,th'); if(!c)return;
  e.preventDefault(); e.stopPropagation();
  const text=(e.clipboardData?.getData('text/plain')||'').replace(/\s*\n\s*/g,' ').trim();
  if(text&&!document.execCommand('insertText',false,text)){c.textContent+=text; sync();}
 },true);
 root.addEventListener('drop',e=>{if(e.target.closest?.('td,th')&&![...e.dataTransfer.files].length){e.preventDefault();}},true);
 // Tablo düğmeleri: odak hücrede kalsın diye mousedown engellenir.
 let cur=null;
 root.addEventListener('focusin',e=>{const c=e.target.closest?.('td,th'); if(c)cur=c;});
 root.addEventListener('mousedown',e=>{if(e.target.closest('.body-table-bar button'))e.preventDefault();});
 root.addEventListener('click',e=>{
  const b=e.target.closest('.body-table-bar button'); if(!b)return;
  const w=b.closest('.body-table'), table=w.querySelector('table');
  const focused=document.activeElement?.closest?.('td,th');
  const c=focused&&w.contains(focused)?focused:cur&&w.contains(cur)?cur:null, tr=c?.parentElement, ci=c?c.cellIndex:table.rows[0].cells.length-1;
  switch(b.dataset.t){
   case 'row': moveTo(addRow(table,tr??table.rows[table.rows.length-1]).cells[Math.max(0,ci)]); break;
   case 'col': delete table.dataset.widths; applyWidths(table); for(const r of table.rows)r.insertBefore(cell(r.rowIndex===0,''),r.cells[ci+1]??null); normalize(table); moveTo(table.rows[tr?tr.rowIndex:0].cells[ci+1]); break;
   case 'delrow': {
    if(table.rows.length<=1)break;
    const r=tr??table.rows[table.rows.length-1], i=r.rowIndex; r.remove(); normalize(table);
    moveTo(table.rows[Math.min(i,table.rows.length-1)].cells[Math.max(0,Math.min(ci,table.rows[0].cells.length-1))]); break;
   }
   case 'delcol': {
    if(table.rows[0].cells.length<=1)break;
    delete table.dataset.widths; applyWidths(table);
    for(const r of table.rows)r.cells[ci]?.remove();
    moveTo(table.rows[tr?tr.rowIndex:0].cells[Math.min(ci,table.rows[0].cells.length-1)]); break;
   }
   case 'text': {
    // Tablo satırları "|" işaretleri olmadan, sekmeyle ayrılmış düz yazıya döner.
    const lines=[...table.rows].map(r=>[...r.cells].map(x=>clean(x.textContent)).join('\t')).join('\n');
    const t=makeText(lines,false); w.replaceWith(t); sync(); const pos=offset(); load(serialize()); focusAt(pos); return;
   }
   case 'drop':
    if(!confirm('Tablo silinsin mi?'))return;
    w.remove(); sync(); load(serialize()); return;
  }
  sync(); resync();
 });
 // Sütun genişliği: tablodaki iki sütunun arasındaki çizgi sürüklenir (yan yana iki sütun birbirinden pay alır);
 // çizgiye çift tık bütün sütunları eşitler (genişlik ayarı kalkar).
 const edgeAt=(table,x)=>{
  const heads=[...(table.rows[0]?.cells||[])];
  for(let i=0;i<heads.length-1;i++){const r=heads[i].getBoundingClientRect(); if(Math.abs(x-r.right)<=5)return i;}
  return -1;
 };
 root.addEventListener('pointermove',e=>{
  const table=e.target.closest?.('.body-table table'); if(!table||root.classList.contains('col-resizing'))return;
  table.classList.toggle('col-edge',edgeAt(table,e.clientX)>=0);
 });
 root.addEventListener('pointerdown',e=>{
  const table=e.target.closest?.('.body-table table'); if(!table||e.button!==0)return;
  const i=edgeAt(table,e.clientX); if(i<0)return;
  e.preventDefault();
  const heads=[...table.rows[0].cells], total=table.getBoundingClientRect().width;
  const start=heads.map(h=>h.getBoundingClientRect().width*100/total), x0=e.clientX, pair=start[i]+start[i+1];
  table.dataset.widths=start.map(x=>x.toFixed(1)).join(','); applyWidths(table);
  root.classList.add('col-resizing'); document.documentElement.classList.add('pane-resizing');
  const move=ev=>{
   const d=(ev.clientX-x0)*100/total, a=Math.max(5,Math.min(pair-5,start[i]+d));
   const ws=[...start]; ws[i]=a; ws[i+1]=pair-a;
   table.dataset.widths=ws.map(x=>x.toFixed(1)).join(','); applyWidths(table);
  };
  const up=()=>{removeEventListener('pointermove',move); removeEventListener('pointerup',up); removeEventListener('pointercancel',up);
   root.classList.remove('col-resizing'); document.documentElement.classList.remove('pane-resizing'); sync(); resync();};
  addEventListener('pointermove',move); addEventListener('pointerup',up); addEventListener('pointercancel',up);
 });
 root.addEventListener('dblclick',e=>{
  const table=e.target.closest?.('.body-table table'); if(!table||edgeAt(table,e.clientX)<0)return;
  e.preventDefault(); delete table.dataset.widths; applyWidths(table); sync(); resync();
 });
 new ResizeObserver(()=>{for(const t of root.querySelectorAll('.body-block'))fit(t); resync();}).observe(root);
 // Etiket ("Açıklama / not") tıklanınca ilk yazı kutusu odaklanır.
 if(area.id)document.querySelector(`label[for="${CSS.escape(area.id)}"]`)?.addEventListener('click',e=>{e.preventDefault(); root.querySelector('.body-block')?.focus();});
 load(area.value);
 return area._editor={root,area,load,sync,serialize,offset,focusAt,reparse,textArea,hasTable};
}
document.addEventListener('DOMContentLoaded',()=>{document.querySelectorAll('textarea[name="Body"]').forEach(bodyEditor);});

// Okuma ekranı sütunları (Kategoriler, Sayfalar, not): üstteki ⠿ tutamaçla sürükleyip başka sütunun yerine bırakılır,
// kenarlarından sürüklenerek genişletilir. Düzen tarayıcıda hatırlanır; tutamaca çift tık düzeni, kenara çift tık o genişliği sıfırlar.
document.addEventListener('DOMContentLoaded',()=>{
 const layout=document.querySelector('[data-panes]'); if(!layout)return;
 const KEY='sayfa-duzeni', DEF={order:['cats','pages','doc'],w:{cats:250,pages:290},c:{}};
 const panes=()=>[...layout.querySelectorAll(':scope > [data-pane]')];
 let st=null; try{st=JSON.parse(localStorage.getItem(KEY)||'null');}catch{}
 if(!st||!Array.isArray(st.order))st=structuredClone(DEF);
 st.w={...DEF.w,...(st.w||{})}; st.c={...(st.c||{})}; // c: daraltılmış (‹ ile) sütunlar
 for(const k of DEF.order)if(!st.order.includes(k))st.order.push(k);
 const save=()=>{try{localStorage.setItem(KEY,JSON.stringify(st));}catch{}};
 const single=matchMedia('(max-width: 800px)');
 const visible=()=>st.order.map(k=>layout.querySelector(`:scope > [data-pane="${k}"]`)).filter(p=>p&&getComputedStyle(p).display!=='none');
 const apply=()=>{
  for(const p of panes())p.style.order=st.order.indexOf(p.dataset.pane);
  const vis=visible();
  layout.style.gridTemplateColumns=single.matches?'':vis.map(p=>{const k=p.dataset.pane; return k==='doc'?'minmax(0,1fr)':st.c[k]?'44px':`${st.w[k]}px`;}).join(' ');
  // En dıştaki kenarlarda ve daraltılmış sütunda genişlik tutamacı yok.
  for(const p of panes()){
   const i=vis.indexOf(p), c=!!st.c[p.dataset.pane];
   p.classList.toggle('pane-collapsed',c);
   const b=p.querySelector(':scope > .pane-collapse');
   if(b){b.setAttribute('aria-expanded',String(!c)); b.title=c?'Sütunu aç':'Sütunu daralt (not alanına yer açar)';}
   p.querySelector('.pane-resize[data-edge="left"]')?.toggleAttribute('hidden',c||single.matches||i<=0);
   p.querySelector('.pane-resize[data-edge="right"]')?.toggleAttribute('hidden',c||single.matches||i<0||i===vis.length-1);
  }
 };
 for(const p of panes()){
  const k=p.dataset.pane;
  const grip=document.createElement('button'); grip.type='button'; grip.className='pane-grip'; grip.textContent='⠿';
  grip.title='Sütunu taşımak için sürükle (çift tık: düzeni sıfırla)'; grip.setAttribute('aria-label','Sütunu taşı');
  p.append(grip);
  grip.addEventListener('pointerdown',e=>{
   if(e.button!==0)return; e.preventDefault(); try{grip.setPointerCapture(e.pointerId);}catch{}
   document.documentElement.classList.add('pane-moving'); p.classList.add('pane-dragging');
   let over=null;
   const move=ev=>{
    const t=visible().find(q=>{const r=q.getBoundingClientRect(); return ev.clientX>=r.left&&ev.clientX<=r.right;})??null;
    if(t!==over){over?.classList.remove('pane-drop'); over=t!==p?t:null; over?.classList.add('pane-drop');}
   };
   const up=()=>{
    grip.removeEventListener('pointermove',move); grip.removeEventListener('pointerup',up); grip.removeEventListener('pointercancel',up);
    document.documentElement.classList.remove('pane-moving'); p.classList.remove('pane-dragging'); over?.classList.remove('pane-drop');
    if(over){const to=st.order.indexOf(over.dataset.pane); st.order.splice(st.order.indexOf(k),1); st.order.splice(to,0,k); apply(); save();}
   };
   grip.addEventListener('pointermove',move); grip.addEventListener('pointerup',up); grip.addEventListener('pointercancel',up);
  });
  grip.addEventListener('dblclick',()=>{st=structuredClone(DEF); apply(); save();});
  // Klavye: ⠿ odaktayken ←/→ sütunu bir yana taşır.
  grip.addEventListener('keydown',e=>{
   if(e.key!=='ArrowLeft'&&e.key!=='ArrowRight')return; e.preventDefault();
   const i=st.order.indexOf(k), j=i+(e.key==='ArrowLeft'?-1:1); if(j<0||j>=st.order.length)return;
   [st.order[i],st.order[j]]=[st.order[j],st.order[i]]; apply(); save(); grip.focus();
  });
  if(k==='doc')continue;
  // ‹ düğmesi: sütunu ince bir şeride daraltır (dar ekranda / bölünmüş pencerede not alanına yer açar), şeride tıklayınca açılır.
  const fold=document.createElement('button'); fold.type='button'; fold.className='pane-collapse';
  fold.innerHTML='<span class="pane-collapse-chev" aria-hidden="true">‹</span><span class="pane-collapse-label"></span>';
  fold.querySelector('.pane-collapse-label').textContent=p.querySelector('.sidebar-top h2')?.textContent.trim()||p.getAttribute('aria-label')||'';
  fold.setAttribute('aria-label',(p.getAttribute('aria-label')||'Sütun')+': aç / daralt');
  fold.addEventListener('click',()=>{st.c[k]=!st.c[k]; apply(); save(); fold.focus();});
  p.prepend(fold);
  for(const edge of ['left','right']){
   const h=document.createElement('div'); h.className='pane-resize'; h.dataset.edge=edge;
   h.title='Genişliği ayarlamak için sürükle (çift tık: varsayılan)'; p.append(h);
   h.addEventListener('pointerdown',e=>{
    if(e.button!==0)return; e.preventDefault(); try{h.setPointerCapture(e.pointerId);}catch{}
    const startX=e.clientX, startW=st.w[k], sign=edge==='right'?1:-1; document.documentElement.classList.add('pane-resizing');
    const move=ev=>{st.w[k]=Math.round(Math.max(160,Math.min(startW+sign*(ev.clientX-startX),760))); apply();};
    const up=()=>{h.removeEventListener('pointermove',move); h.removeEventListener('pointerup',up); h.removeEventListener('pointercancel',up);
     document.documentElement.classList.remove('pane-resizing'); save();};
    h.addEventListener('pointermove',move); h.addEventListener('pointerup',up); h.addEventListener('pointercancel',up);
   });
   h.addEventListener('dblclick',()=>{st.w[k]=DEF.w[k]; apply(); save();});
  }
 }
 apply();
 // Yer daralınca (yapışkan sütun açılınca, pencere küçülünce) gizlenen sütuna göre yeniden kurulur.
 new ResizeObserver(()=>apply()).observe(layout.parentElement);
 single.addEventListener('change',apply);
});

// ZIP olarak dışa aktar (/DisariAktar): kategori kutusu altındaki bölümlerin hepsini seçer/bırakır; bölümlerin bir kısmı
// seçiliyse kategori yarım işaretli olur (gönderilmez, sadece seçili bölümler gider). Altta seçili sayfa sayısı yazar.
document.addEventListener('DOMContentLoaded',()=>{
 const form=document.querySelector('[data-export]'); if(!form)return;
 const cats=[...form.querySelectorAll('.export-cat')].map(li=>({box:li.querySelector('input[name="cat"]'),parts:[...li.querySelectorAll('.export-part input:not(:disabled)')]}));
 const summary=form.querySelector('[data-export-summary]'), submit=form.querySelector('[data-export-submit]');
 const refresh=()=>{
  let pages=0;
  for(const c of cats){
   if(c.box.disabled)continue;
   if(c.parts.length){
    const on=c.parts.filter(p=>p.checked);
    c.box.checked=on.length===c.parts.length; c.box.indeterminate=on.length>0&&!c.box.checked;
    pages+=c.box.checked?+c.box.dataset.count:on.reduce((n,p)=>n+ +p.dataset.count,0);
   } else if(c.box.checked) pages+=+c.box.dataset.count;
  }
  summary.textContent=`Seçili: ${pages} sayfa`; submit.disabled=pages===0;
 };
 form.addEventListener('change',e=>{
  const c=cats.find(c=>c.box===e.target); if(c)c.parts.forEach(p=>p.checked=c.box.checked);
  refresh();
 });
 form.querySelectorAll('[data-export-all]').forEach(b=>b.addEventListener('click',()=>{
  const on=b.dataset.exportAll==='true';
  for(const c of cats){if(c.box.disabled)continue; c.box.checked=on; c.parts.forEach(p=>p.checked=on);}
  refresh();
 }));
 // Kategorinin tamamı seçiliyse bölümleri ayrıca gönderme (adres kısa kalsın); yarım seçili kategori zaten gönderilmez.
 form.addEventListener('submit',()=>{
  for(const c of cats)if(c.box.checked)c.parts.forEach(p=>p.disabled=true);
  setTimeout(()=>cats.forEach(c=>c.parts.forEach(p=>p.disabled=false)),0);
 });
 refresh();
});

// Kategori önerisi: not formunda başlık / açıklama / kod yazılırken (yazmaya ara verince) sunucu en uygun kategoriyi söyler
// (/Notes/SuggestCategory). Öneri seçili kategoriden farklıysa seçicinin altında görünür; tıklayınca o kategori seçilir.
// Projeler seçiliyken öneri gösterilmez (firma notu metinden ayırt edilemez).
document.addEventListener('DOMContentLoaded',()=>{
 const box=document.querySelector('[data-cat-suggest]'), select=document.querySelector('#CategoryId'); if(!box||!select)return;
 const form=select.form;
 const field=n=>form.querySelector(`[name="${n}"]`);
 let timer=0, last='', ctrl=null, current=null;
 const render=()=>{
  const s=current, picked=select.value;
  // Seçili kategori zaten öneriyse sadece (varsa) ikinci seçenek gösterilir; gösterilecek bir şey yoksa satır gizlenir.
  const opts=s&&picked!==select.dataset.projectsId?[s,...(s.alternatives||[])].filter(o=>String(o.id)!==picked):[];
  if(!opts.length){box.hidden=true; box.replaceChildren(); return;}
  const label=document.createElement('span'); label.className='cat-suggest-label'; label.textContent=String(s.id)===picked?'Diğer seçenek:':'Önerilen:';
  const items=opts.map((o,i)=>{
   const b=document.createElement('button'); b.type='button'; b.className='cat-suggest-pick'; b.dataset.id=o.id;
   b.title=o===s&&s.hits?.length?`İpuçları: ${s.hits.join(', ')}`:'Bu kategoriyi seç';
   const code=document.createElement('span'); code.className='tcode tcode-s'; code.textContent=o.code;
   b.append(code,' ',o.name); return i>0?[document.createTextNode(' ya da '),b]:[b];
  }).flat();
  const why=document.createElement('span'); why.className='cat-suggest-why muted';
  if(s.hits?.length&&opts[0]===s)why.textContent=`(${s.hits.slice(0,3).join(', ')})`;
  box.replaceChildren(label,...items,why); box.hidden=false;
 };
 const ask=async()=>{
  const data={title:field('Title')?.value||'',body:field('Body')?.value||'',code:field('Code')?.value||''};
  const key=JSON.stringify(data); if(key===last)return; last=key;
  ctrl?.abort(); ctrl=new AbortController();
  try{
   const r=await fetch('/Notes/SuggestCategory',{method:'POST',headers:{'Content-Type':'application/json'},body:key,signal:ctrl.signal});
   current=r.status===200?await r.json():null; render();
  }catch(e){if(e.name!=='AbortError'){current=null; render();}}
 };
 form.addEventListener('input',e=>{if(e.target===select)return; clearTimeout(timer); timer=setTimeout(ask,700);});
 select.addEventListener('change',render);
 box.addEventListener('click',e=>{
  const b=e.target.closest('.cat-suggest-pick'); if(!b)return;
  select.value=b.dataset.id; select.dispatchEvent(new Event('change',{bubbles:true})); select.focus();
 });
 // Yeni notta alanlar dolu açıldıysa (ör. hata sonrası form geri geldi) hemen sor; düzenlemede ancak yazınca.
 if(select.value==='0')ask();
});
