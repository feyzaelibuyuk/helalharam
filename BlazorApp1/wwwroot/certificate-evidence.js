// Multipart browser bridge. Server-side validation and storage are unchanged.
document.addEventListener('submit', async event => {
  const form=event.target;
  if(!(form instanceof HTMLFormElement)||!form.matches('[data-evidence-form]'))return;
  event.preventDefault();
  const status=form.querySelector('[data-evidence-status]');
  const button=form.querySelector('button[type="submit"]');
  if(button.disabled)return;
  button.disabled=true;status.textContent=form.dataset.submitting;
  try {
    const response=await fetch(form.action,{method:'POST',body:new FormData(form),credentials:'same-origin',headers:{Accept:'application/json'}});
    const data=await response.json();
    if(response.ok){status.textContent=(response.status===201?form.dataset.saved:form.dataset.duplicate)+' '+form.dataset.trackingPrefix+' '+data.id;form.querySelectorAll('input,select,textarea').forEach(x=>x.disabled=true);}
    else {status.textContent=response.status===400?form.dataset.validationError:response.status===409?form.dataset.conflict:response.status===429?form.dataset.limited:response.status===503?form.dataset.unavailable:form.dataset.failed;button.disabled=false;}
  }catch{status.textContent=form.dataset.connectionError;button.disabled=false;}
});
