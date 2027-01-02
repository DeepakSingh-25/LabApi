var s=`
.sheet { box-sizing: border-box; min-width: 520px; padding: 24px; background: #fff; color: #1e293b; font: 13px/1.45 "Segoe UI", Arial, sans-serif; }
.sheet * { box-sizing: border-box; }

.sheet-head { display: flex; align-items: flex-start; gap: 16px; padding-bottom: 12px; border-bottom: 2px solid #1264c8; }
.sheet-head img { max-width: 110px; max-height: 70px; object-fit: contain; }
.sheet-head h1 { margin: 0; color: #0f2a4a !important; font-size: 20px; line-height: 1.2; }
.sheet-head p, .sheet-note, .sheet-foot { margin: 3px 0 0; color: #475569 !important; font-size: 11.5px; }
.sheet h2 { margin: 16px 0 8px; color: #0f2a4a !important; font-size: 15px; }
.sheet-facts { display: grid; grid-template-columns: 1fr 1fr; gap: 3px 24px; margin: 12px 0; }
.sheet-facts div { display: flex; gap: 8px; }
.sheet-facts dt { min-width: 92px; color: #64748b; font-weight: 400; }
.sheet-facts dd { margin: 0; font-weight: 600; overflow-wrap: anywhere; }
.sheet table { width: 100%; margin: 6px 0; border-collapse: collapse; }
.sheet th { padding: 6px 8px; border-bottom: 1px solid #94a3b8; background: #f1f5f9; color: #334155 !important; font-size: 11.5px; text-align: left; }
.sheet td { padding: 6px 8px; border-bottom: 1px solid #e2e8f0; vertical-align: top; overflow-wrap: anywhere; }
.sheet .money { text-align: right; white-space: nowrap; }
.sheet tr { break-inside: avoid; }
.sheet .total td { border-top: 1px solid #94a3b8; border-bottom: 0; font-size: 14px; font-weight: 700; }
.sheet .abnormal { font-weight: 700; }
.sheet-test { break-inside: avoid-page; }
.sheet-sign { margin: 34px 0 0 auto; width: 230px; color: #1e293b !important; padding-top: 6px; border-top: 1px solid #94a3b8; text-align: center; white-space: pre-line; }
.sheet-foot { margin-top: 18px; padding-top: 8px; border-top: 1px solid #e2e8f0; white-space: pre-line; }
.sheet-stamp { color: #b91c1c !important; font-weight: 700; }
.sheet + .sheet { break-before: page; }
`;function h(a,n,r=`A4`){let e=document.createElement(`iframe`);e.setAttribute(`aria-hidden`,`true`),e.style.cssText=`position:fixed;width:0;height:0;border:0;visibility:hidden`,document.body.appendChild(e);let t=e.contentDocument,i=t.createElement(`style`);i.textContent=`@page { size: ${r}; margin: 12mm; } body { margin: 0; -webkit-print-color-adjust: exact; print-color-adjust: exact; } ${n} .sheet { padding: 0; min-width: 0; }`,t.head.appendChild(i),t.title=document.title,t.body.appendChild(t.importNode(a,!0));let o=e.contentWindow;o.addEventListener(`afterprint`,()=>setTimeout(()=>e.remove())),Promise.all([...t.images].map(p=>p.decode().catch(()=>{}))).then(()=>{o.focus(),o.print()})}export{s as n,h as t};