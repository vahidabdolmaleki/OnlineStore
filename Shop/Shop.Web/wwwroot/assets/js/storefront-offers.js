(async () => {
 const byId=id=>document.getElementById(`offer-${id}`), message=byId('message'), card=byId('card');
 byId('nav')?.remove();
 const {el,link,url,image,get,money,num}=Store;
 try {
  const response=await fetch('/storefront/offers',{signal:AbortSignal.timeout(12000)});
  if(!response.ok)throw Error();
  const products=await response.json();
  if(!Array.isArray(products))throw Error();
  if(!products.length){ message.textContent='فعلاً محصول تخفیف‌داری نداریم.'; return; }
  message.hidden=true;
  {
   const p=products[0], a=link('',url(p.id)), photo=el('div','','text-center my-2'), badge=el('span',`${num.format(Math.round((1-p.discountPrice/p.price)*1000)/10)}٪ تخفیف`,'badge bg-danger');
   a.className='d-block text-decoration-none text-reset';
   const price=el('div','','d-flex flex-wrap gap-2 align-items-baseline'); price.append(el('strong',money(p.discountPrice)),el('del',money(p.price),'text-muted'));
   a.append(badge,photo,el('h3',p.name,'font-16 mb-2'),price); card.replaceChildren(a);
   get(p.id).catch(()=>null).then(data=>{
    if(!photo.isConnected)return;
    const main=data?.images?.slice().sort((x,y)=>Number(y.isMain)-Number(x.isMain)||x.sortOrder-y.sortOrder)[0];
    photo.append(image(main,data?.imageBase,p.name)); const img=photo.querySelector('img'); if(img){img.style.height='150px';img.style.objectFit='contain';}
   });
  }
 } catch {message.textContent='دریافت پیشنهادهای تخفیف‌دار ممکن نشد.';message.hidden=false;}
})();
