import { Component, inject, signal, OnInit, OnDestroy } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { Subscription } from 'rxjs';
import { MarketplaceService, Listing, Category, Status, types, conditions, priceLabel, typeLabel, completionLabel } from './marketplace.service';
import { MarketplaceCardComponent } from './marketplace-card.component';
@Component({standalone:true,imports:[FormsModule,RouterLink,MatButtonModule,DatePipe,MarketplaceCardComponent],
 templateUrl:'./marketplace.html',styleUrl:'./marketplace.scss'})
export class MarketplaceComponent implements OnInit,OnDestroy {
 private api=inject(MarketplaceService);private route=inject(ActivatedRoute);
 mode=this.route.snapshot.data['mode'] as string;
 rows=signal<Listing[]>([]); item=signal<Listing|null>(null); categories=signal<Category[]>([]);
 loading=signal(false);busy=signal(false);error=signal('');total=signal(0);page=1;
 types=types;conditions=conditions;priceLabel=priceLabel;typeLabel=typeLabel;completionLabel=completionLabel;
 filters:Record<string,string|number>={q:'',categoryId:'',listingType:'',condition:'',minPrice:'',maxPrice:'',sort:'newest',status:''};
 selectedImage=signal(0);
 private subscriptions=new Subscription();private request?:Subscription;
 ngOnInit() {
   this.subscriptions.add(this.api.categories().subscribe({next:x=>this.categories.set(x),error:()=>this.error.set('Could not load categories. Please retry.')}));
   this.subscriptions.add(this.route.paramMap.subscribe(()=>this.load()));
 }
 ngOnDestroy(){this.subscriptions.unsubscribe();this.request?.unsubscribe();}
 load(page=1) {
   this.page=page;this.loading.set(true);this.error.set('');this.request?.unsubscribe();
   const id=this.route.snapshot.paramMap.get('id');
   if(this.mode==='detail'&&id) this.request=this.api.detail(id).subscribe({next:x=>{this.item.set(x);this.selectedImage.set(0);this.loading.set(false);},error:e=>this.failed(e)});
   else this.request=this.api.browse({...this.filters,page},this.mode==='mine').subscribe({next:x=>{this.rows.set(x.items);this.total.set(x.total);this.loading.set(false);},error:e=>this.failed(e)});
 }
 clear(){this.filters={q:'',categoryId:'',listingType:'',condition:'',minPrice:'',maxPrice:'',sort:'newest',status:''};this.load();}
 failed(e:any){this.loading.set(false);this.busy.set(false);this.error.set(e.error?.message??'Could not connect. Please retry.');}
 eligible(x:Listing){return x.status==='Active'||x.status==='Reserved';}
 change(x:Listing,status:Status|'Renew') {
   const label=status==='Completed'?completionLabel(x.listingType):status;
   if(!window.confirm(label+' this listing?'))return;
   this.busy.set(true);this.error.set('');
   this.subscriptions.add((status==='Renew'?this.api.renew(x):this.api.status(x,status)).subscribe({next:y=>{this.busy.set(false);if(this.mode==='detail')this.item.set(y);else this.load(this.page);},error:e=>this.failed(e)}));
 }
 whatsapp(x:Listing){return 'https://wa.me/'+(x.whatsAppNumber??x.contactNumber).replace(/[^0-9]/g,'')+'?text='+encodeURIComponent('Hello, I am interested in your Marketplace listing: '+x.title);}
}
