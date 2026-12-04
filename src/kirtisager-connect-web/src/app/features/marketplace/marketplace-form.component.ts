import { Component, inject, signal, OnInit, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom, Subscription } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { MarketplaceService, Listing, ListingInput, ListingType, Category, types, conditions } from './marketplace.service';

@Component({standalone:true,imports:[FormsModule,RouterLink,MatButtonModule],templateUrl:'./marketplace-form.html',styleUrl:'./marketplace.scss'})
export class MarketplaceFormComponent implements OnInit,OnDestroy {
 private api=inject(MarketplaceService);private route=inject(ActivatedRoute);private router=inject(Router);private auth=inject(AuthService);
 types=types;conditions=conditions;categories=signal<Category[]>([]);listing=signal<Listing|null>(null);
 busy=signal(false);loading=signal(false);error=signal('');notice=signal('');
 selections=signal<{file:File;url:string}[]>([]);
 input:ListingInput={listingType:'ForSale',categoryId:'',title:'',description:'',price:null,isNegotiable:false,itemCondition:null,expectedExchangeItem:null,contactNumber:this.auth.currentUser?.mobileNumber??'',whatsAppNumber:null,contactPreference:'Both'};
 private subscriptions=new Subscription();
 async ngOnInit(){
   this.loading.set(true);
   try {
     this.categories.set(await firstValueFrom(this.api.categories()));
     const id=this.route.snapshot.paramMap.get('id');
     if(id){const x=await firstValueFrom(this.api.detail(id));if(!x.isOwner||!['Active','Reserved'].includes(x.status))throw new Error('This listing cannot be edited.');
       this.listing.set(x);
       this.input={listingType:x.listingType,categoryId:x.categoryId,title:x.title,description:x.description,price:x.price,isNegotiable:x.isNegotiable,itemCondition:x.itemCondition,expectedExchangeItem:x.expectedExchangeItem,contactNumber:x.contactNumber,whatsAppNumber:x.whatsAppNumber,contactPreference:x.contactPreference,version:x.version};}
   }catch(e:any){this.error.set(e.error?.message??e.message??'Could not load the form.');}
   finally{this.loading.set(false);}
 }
 ngOnDestroy(){this.subscriptions.unsubscribe();this.selections().forEach(x=>URL.revokeObjectURL(x.url));}
 changeType(type:ListingType){
   if(type===this.input.listingType)return;
   this.input.listingType=type;this.input.price=type==='GiveAway'?0:null;this.input.isNegotiable=false;this.input.expectedExchangeItem=null;this.input.itemCondition=null;
 }
 validation():string {
   if(!this.input.categoryId)return 'Choose a category.';
   if(this.input.title.trim().length<2||this.input.description.trim().length<5)return 'Enter a title and a description of at least five characters.';
   if(this.input.listingType==='ForSale'&&!(Number(this.input.price)>0))return 'Sale price must be greater than zero.';
   if(this.input.price!=null&&(this.input.price<0||this.input.price>9999999999.99||Math.abs(this.input.price*100-Math.round(this.input.price*100))>0.0001))return 'Enter a valid price with up to two decimal places.';
   if(this.input.listingType!=='LookingToBuy'&&!this.input.itemCondition)return 'Choose the item condition.';
   if(this.input.listingType==='Exchange'&&!this.input.expectedExchangeItem?.trim())return 'Describe what you would like in exchange.';
   if(!/^[+0-9 ()-]{7,30}$/.test(this.input.contactNumber))return 'Enter a valid contact mobile.';
   return '';
 }
 select(event:Event){
   const control=event.target as HTMLInputElement;
   const files=Array.from(control.files??[]);control.value='';this.error.set('');
   if(files.length+this.selections().length+(this.listing()?.images.length??0)>5){this.error.set('Choose up to five images in total.');return;}
   if(files.some(f=>f.size>5*1024*1024||f.size===0||!['image/jpeg','image/png','image/webp'].includes(f.type))){this.error.set('Choose JPEG, PNG or WebP images up to 5 MB each. Convert iPhone HEIC photos to JPEG first.');return;}
   this.selections.update(items=>[...items,...files.map(file=>({file,url:URL.createObjectURL(file)}))]);
 }
 removeSelection(index:number){const list=[...this.selections()];URL.revokeObjectURL(list[index].url);list.splice(index,1);this.selections.set(list);}
 moveSelection(index:number){const list=[...this.selections()];[list[index-1],list[index]]=[list[index],list[index-1]];this.selections.set(list);}
 async removePhoto(id:string){
   const x=this.listing();if(!x||!window.confirm('Remove this photograph?'))return;
   await this.photoAction(()=>firstValueFrom(this.api.remove(x,id)));
 }
 async primary(id:string){
   const x=this.listing();if(!x)return;
   await this.photoAction(()=>firstValueFrom(this.api.reorder(x,[id,...x.images.filter(p=>p.id!==id).map(p=>p.id)])));
 }
 private async photoAction(action:()=>Promise<Listing>){
   this.busy.set(true);this.error.set('');
   try{const x=await action();this.listing.set(x);this.input.version=x.version;}
   catch(e:any){this.error.set(e.error?.message??'Could not update photos. Please retry.');}
   finally{this.busy.set(false);}
 }
 async save(){
   const message=this.validation();if(message){this.error.set(message);return;}
   this.busy.set(true);this.error.set('');
   try {
     if(this.input.contactPreference==='Call')this.input.whatsAppNumber=null;
     let x=await firstValueFrom(this.api.save(this.input,this.listing()?.id));
     this.listing.set(x);this.input.version=x.version;this.notice.set('Your listing is published. Uploading selected photos…');
     while(this.selections().length){
       const selected=this.selections()[0];
       x=await firstValueFrom(this.api.upload(x,selected.file));this.listing.set(x);this.input.version=x.version;
       this.removeSelection(0);
     }
     await this.router.navigate(['/marketplace',x.id]);
   }catch(e:any){this.error.set((this.listing()?'Your listing is saved. ':'')+(e.error?.message??'Could not finish. Check your connection and retry.')+(this.selections().length?' Remaining photos are kept here for retry.':''));}
   finally{this.busy.set(false);this.notice.set('');}
 }
}
