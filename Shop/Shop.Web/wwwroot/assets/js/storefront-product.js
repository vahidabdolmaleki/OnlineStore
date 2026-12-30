(async () => {
 const {num,money,el,get,add} = Store;
 const $ = id => document.getElementById('store-'+id);
 const id = new URLSearchParams(location.search).get('id');
 if (!/^[1-9]\d{0,9}$/.test(id || '') || Number(id)>2147483647) { $('message').textContent='محصولی انتخاب نشده است.'; return; }
 try {
  const {product:p,details:d,colors,variants,images,imageBase}=await get(id);
  document.title=`${p.name} | ظروف‌لند`;
  $('name').textContent=p.name; $('code').textContent=p.code || '';
  $('description').textContent=p.description || '';
  $('category').textContent=p.categoryName || 'دسته‌بندی'; $('category').href=`category.html?categoryId=${encodeURIComponent(p.categoryId)}`;
  const fields={brand:'برند',material:'جنس',countryOfOrigin:'کشور سازنده',weight:'وزن',height:'ارتفاع',length:'طول',width:'عرض',radius:'شعاع',productionDate:'تاریخ تولید',expireDate:'تاریخ انقضا',batchNumber:'شماره بچ',returnConditions:'شرایط مرجوعی',washingConditions:'شرایط شست‌وشو'};
  const date=new Intl.DateTimeFormat('fa-IR-u-ca-persian',{dateStyle:'short',timeZone:'UTC'});
  const dl=$('details').querySelector('dl'), features=$('features').querySelector('ul');
  for(const [key,label] of Object.entries(fields)) {
   const value=d?.[key]; if(value==null || value==='') continue;
   const parsed=key.endsWith('Date') ? Date.parse(String(value).slice(0,10)) : NaN;
   const text=Number.isFinite(parsed) ? date.format(parsed) : typeof value==='number' ? num.format(value) : value;
   dl.append(el('dt',label,'col-5 col-sm-4'),el('dd',text,'col-7 col-sm-8'));
   if(['brand','material','countryOfOrigin','weight'].includes(key)) { const li=el('li','','nav item'); li.append(el('span',`${label}: `),el('strong',text)); features.append(li); }
  }
  $('features').hidden=!features.children.length; $('details').hidden=!dl.children.length;
  if(d?.returnConditions) { $('return').hidden=false; $('return').textContent=d.returnConditions; }
  const catalog=Array.isArray(variants) ? variants : [], palette=(Array.isArray(colors)?colors:[]).filter(c=>catalog.some(v=>v.productColorId===c.id));
  const basePrice=p.discountPrice>0 && p.discountPrice<p.price?p.discountPrice:p.price;
  let color=null, selected=null, max=0, available=[], index=0;
  const qty=$('qty');
  function choice(group,value,label,checked,disabled,change,swatch) {
   const uid=`${group}-${value}`, input=el('input','','btn-check'), text=el('label','','btn rounded-3');
   Object.assign(input,{type:'radio',name:group,id:uid,checked,disabled}); input.onchange=change; text.htmlFor=uid;
   if(/^#[\da-f]{6}$/i.test(swatch || '')) { const dot=el('span'); dot.style.backgroundColor=swatch; text.append(dot); }
   text.append(document.createTextNode(label)); $(group).append(input,text);
  }
  function drawChoices() {
   $('colors').replaceChildren(); $('variants').replaceChildren();
   $('color-group').hidden=!p.hasVariants || !palette.length; $('variant-group').hidden=!p.hasVariants || (palette.length>0 && color===null);
   for(const c of palette) choice('colors',c.id,c.colorName,c.id===color,!catalog.some(v=>v.productColorId===c.id && v.stockQuantity>0),()=>{
    color=c.id; const inStock=catalog.filter(v=>v.productColorId===color && v.stockQuantity>0); selected=inStock.length===1?inStock[0]:null; drawChoices(); update(); (document.getElementById(`variants-${selected?.id}`)||$('variants').querySelector('input:not(:disabled)'))?.focus();
   },c.colorCode);
   for(const v of catalog.filter(v=>!palette.length || v.productColorId===color)) choice('variants',v.id,`${v.sku || num.format(v.id)}${v.stockQuantity>0?'':' (ناموجود)'}`,selected?.id===v.id,!(v.stockQuantity>0),()=>{selected=v;update();});
  }
  function drawPhotos() {
   const host=$('photo'), thumbs=$('thumbs'), photo=available[index];
   host.replaceChildren(); thumbs.replaceChildren();
   for(const button of [$('prev'),$('next')]) button.hidden=available.length<2;
   thumbs.hidden=available.length<2; thumbs.style.display=thumbs.hidden?'none':'flex';
   if(!photo) {host.textContent='تصویر در دسترس نیست';return;}
   const img=el('img','','img-fluid rounded'); img.src=photo.src; img.alt=photo.alt; img.style.maxHeight='clamp(225px,25vw,365px)'; img.style.objectFit='contain'; host.append(img);
   available.forEach((x,i)=>{const b=el('button','','btn btn-light flex-shrink-0 border'); b.type='button'; b.setAttribute('aria-label',`تصویر ${num.format(i+1)}`); b.setAttribute('aria-pressed',String(index===i)); if(i===index)b.classList.add('border-primary'); const im=el('img'); Object.assign(im,{src:x.src,alt:'',width:64,height:64}); im.style.objectFit='contain'; b.append(im); b.onclick=()=>{index=i;drawPhotos();thumbs.children[i]?.focus();}; thumbs.append(b);});
  }
  const move=step=>{if(available.length>1){index=(index+step+available.length)%available.length;drawPhotos();}};
  $('prev').onclick=()=>move(-1); $('next').onclick=()=>move(1);
  const photos=(Array.isArray(images)?images:[]).slice().sort((a,b)=>Number(b.isMain)-Number(a.isMain)||a.sortOrder-b.sortOrder).flatMap(x=>{try{const u=new URL(x.url,imageBase);return x.url && /^https?:$/.test(u.protocol) && u.origin===new URL(imageBase).origin ? [{src:u.href,alt:x.altText||p.name,variant:x.productVariantId}]:[];}catch{return [];}});
  let loaded=[];
  function arrangePhotos(){available=loaded.slice().sort((a,b)=>Number(!!selected && b.variant===selected.id)-Number(!!selected && a.variant===selected.id));index=0;drawPhotos();}
  function sync(){const n=Number(qty.value); $('minus').disabled=!max || n<=1; $('plus').disabled=!max || n>=max;}
  function update(){
   const raw=Number(selected?.stockQuantity ?? (p.hasVariants?0:(p.stockQuantity ?? Number.MAX_SAFE_INTEGER))); max=Number.isSafeInteger(raw) && raw>0 ? raw:0;
   $('price').textContent=money(selected?.price ?? basePrice);
   $('stock').textContent=selected ? `موجودی: ${num.format(max)}` : p.hasVariants ? (catalog.some(v=>v.stockQuantity>0)?'برای خرید گزینهٔ محصول را انتخاب کنید.':'ناموجود') : max===0?'ناموجود':max===Number.MAX_SAFE_INTEGER?'':`موجودی: ${num.format(max)}`;
   qty.disabled=$('add').disabled=!max; qty.max=String(max); qty.value='1'; $('status').textContent='';sync();arrangePhotos();
  }
  qty.oninput=sync;
  for(const [name,step] of [['minus',-1],['plus',1]]) $(name).onclick=()=>{qty.value=String(Math.max(1,Math.min(max,(Number(qty.value)||1)+step)));sync();};
  $('form').onsubmit=e=>{e.preventDefault();const n=Number(qty.value); if(!max||!Number.isSafeInteger(n)||n<1||n>max)return; const option=selected?[palette.find(c=>c.id===selected.productColorId)?.colorName?.trim(),selected.sku].filter(Boolean).join(' — '):''; try { $('status').textContent=add({id:p.id,variant:selected?.id??null,qty:n,name:p.name,option,price:selected?.price??basePrice},max)?'به سبد خرید اضافه شد.':'تعداد درخواستی با احتساب سبد بیشتر از موجودی است.'; } catch { $('status').textContent='ذخیرهٔ سبد در مرورگر ممکن نشد.'; }};
  drawChoices();update();$('message').hidden=true;$('layout').hidden=false;
  if(photos.length){$('photo').textContent='در حال دریافت تصویر…'; const results=await Promise.all(photos.map(photo=>new Promise(resolve=>{const img=new Image();const timer=setTimeout(()=>resolve(null),6500); const finish=x=>{clearTimeout(timer);resolve(x);};img.onload=()=>finish(photo);img.onerror=()=>finish(null);img.src=photo.src;})));loaded=results.filter(Boolean);arrangePhotos();}
 }catch(e){$('message').textContent=e.message==='محصول فعال پیدا نشد.'?e.message:'دریافت اطلاعات محصول ممکن نشد.'; $('message').hidden=false;}
})();
