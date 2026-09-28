import { chromium } from '/tmp/vt2/frontend/node_modules/playwright/index.mjs';
const b=await chromium.launch({executablePath:'/opt/pw-browsers/chromium'});
const p=await b.newPage({viewport:{width:770,height:1662},deviceScaleFactor:2});
for(const l of ['en','vi']){await p.goto('file:///tmp/vt2/audit/card.html?lang='+l);await p.evaluate(()=>document.fonts.ready);await p.waitForTimeout(800);
await p.locator('.card').screenshot({path:`/tmp/vt2/audit/card-${l}.png`,omitBackground:true});}
await b.close();
