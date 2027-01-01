(async () => {
 const root=document.querySelector('[data-articles]'); if(!root)return;
 const $=s=>root.querySelector(s), mode=root.dataset.articles, status=$('[data-article-status]'), q=new URLSearchParams(location.search);
 const number=new Intl.NumberFormat('fa-IR'), persian=new Intl.DateTimeFormat('fa-IR-u-ca-persian',{dateStyle:'long',timeZone:'Asia/Tehran'});
 function el(tag,text,cls){const n=document.createElement(tag);if(text)n.textContent=text;if(cls)n.className=cls;return n;}
 function date(v){if(!v)return el('span');const raw=String(v), d=new Date(/T/.test(raw)&&!/(?:Z|[+-]\d\d:\d\d)$/i.test(raw)?raw+'Z':raw);if(!Number.isFinite(+d))return el('span');const t=el('time',persian.format(d),'article-date');t.dateTime=d.toISOString();return t;}
 function image(raw, alt=''){if(!raw||typeof raw!=='string')return;const m=/^\/?article-images\/([\w-]+\.(?:jpe?g|png|webp|gif|avif))$/i.exec(raw);let src=m?'/storefront/articles/image/'+m[1]:null;if(!src){try{const u=new URL(raw);if(u.protocol==='https:' || (u.protocol==='http:' && location.protocol==='http:'))src=u.href;}catch{}}if(!src)return;const i=el('img');i.loading='lazy';i.alt=alt;i.onerror=()=>i.remove();i.src=src;return i;}
 async function get(path){const r=await fetch(path,{headers:{Accept:'application/json'}});if(!r.ok)throw Object.assign(new Error(),{http:r.status});return await r.json();}
 function card(a){const link=el('a',null,'article-card');link.href='article.html?slug='+encodeURIComponent(a.slug);const cover=el('div',null,'article-cover');const img=image(a.featuredImageUrl);if(img)cover.append(img);cover.append(date(a.publishedAtUtc),el('h2',a.title,'article-card-title'));link.append(cover);if(mode==='list'&&(a.summary||a.readingTimeMinutes>0)){const info=el('div',null,'article-card-info');if(a.summary)info.append(el('p',a.summary));if(a.readingTimeMinutes>0)info.append(el('small',number.format(a.readingTimeMinutes)+' دقیقه مطالعه'));link.append(info);}return link;}
 function appendContent(parent, content){const raw=String(content??'');if(!/<(?:p|div|h[1-6]|ul|ol|br|section|strong)\b/i.test(raw)){parent.append(el('p',raw,'article-plain'));return;}const tpl=el('template');tpl.innerHTML=raw;const tags=new Set('P DIV H2 H3 H4 UL OL LI BR STRONG B EM I BLOCKQUOTE PRE CODE HR'.split(' '));function copy(from,to){for(const x of from.childNodes){if(x.nodeType===3)to.append(document.createTextNode(x.data));else if(x.nodeType===1&&!['SCRIPT','STYLE','IFRAME','OBJECT','SVG','MATH','TEMPLATE'].includes(x.tagName)){if(tags.has(x.tagName)){const n=el(x.tagName);copy(x,n);to.append(n);}else copy(x,to);}}}copy(tpl.content,parent);}
 try{
  if(mode==='detail'){
   const slug=q.get('slug');if(!slug||slug.length>300||/[\\/]/.test(slug)||slug==='.'||slug==='..'){status.textContent='مقاله پیدا نشد.';return;}
   const a=await get('/storefront/articles/by-slug/'+encodeURIComponent(slug));$('h1').textContent=a.title;document.title=a.title+' | ظروف‌لند';
   const article=$('[data-article-detail]'), info=el('div',null,'article-meta');info.append(date(a.publishedAtUtc));if(a.author)info.append(el('span',[a.author.firstName,a.author.lastName].filter(Boolean).join(' ')));if(a.category?.title)info.append(el('span',a.category.title));if(a.readingTimeMinutes>0)info.append(el('span',number.format(a.readingTimeMinutes)+' دقیقه مطالعه'));article.append(info);
   const cover=image(a.featuredImage?.url,a.title);if(cover)article.append(cover);if(a.summary)article.append(el('p',a.summary,'article-lead'));const body=el('div',null,'article-body');appendContent(body,a.content);article.append(body);
   const gallery=el('div',null,'article-gallery');for(const x of a.images??[]){if(x.url===a.featuredImage?.url)continue;const i=image(x.url,x.altText||'');if(i){const fig=el('figure');fig.append(i);if(x.caption)fig.append(el('figcaption',x.caption));gallery.append(fig);}}if(gallery.childElementCount)article.append(gallery);status.hidden=true;return;
  }
  const page=Math.min(100000,Math.max(1,parseInt(q.get('page'),10)||1)), size=mode==='home'?3:12;
  const a=await get(`/storefront/articles?page=${mode==='home'?1:page}&pageSize=${size}`);if(!Array.isArray(a.items))throw new Error();
  $('[data-article-grid]').replaceChildren(...a.items.slice(0,size).map(card));status.hidden=a.items.length>0;status.textContent=page>1&&mode==='list'?'در این صفحه مقاله‌ای نیست.':'هنوز مقاله‌ای منتشر نشده است.';
  if(mode==='list'){
   const nav=$('[data-article-pages]'), last=Math.min(100000,Math.max(1,Math.ceil(a.total/size)));function step(n,text){const x=el('a',text,'article-back');x.href='blog.html?page='+n;nav.append(x);}
   if(page>1)step(Math.min(page-1,last),'صفحهٔ قبل');if(last>1&&page<=last)nav.append(el('span','صفحهٔ '+number.format(page)+' از '+number.format(last)));if(page<last)step(page+1,'صفحهٔ بعد');
  }
 }catch(e){status.textContent=mode==='detail'&&e.http===404?'مقاله پیدا نشد.':'دریافت مقالات ممکن نشد. دوباره تلاش کنید.';if(!(mode==='detail'&&e.http===404)){const retry=el('button','تلاش دوباره','btn btn-sm main-color-two-bg ms-2');retry.onclick=()=>location.reload();status.append(' ',retry);}}
})();
