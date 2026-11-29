import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { ToastrService } from 'ngx-toastr';
import { BehaviorSubject, Observable, of } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from 'src/environments/environment';
import { AccountService } from '../account/account.service';
import { Basket, IBasket, IBasketItem, IBasketTotals } from '../shared/models/basket';
import { IDeliveryMethod } from '../shared/models/deliveryMethod';
import { IProduct } from '../shared/models/product';

@Injectable({
  providedIn: 'root'
})
export class BasketService {
  baseUrl = environment.apiUrl;
  private basketSource = new BehaviorSubject<IBasket>(null);
  basket$ = this.basketSource.asObservable();
  private basketTotalSource = new BehaviorSubject<IBasketTotals>(null);
  basketTotal$ = this.basketTotalSource.asObservable();
  shipping = 0;

  private readonly pendingKey = 'pending_basket_item';
  // رقم باسكت المستخدم الحالي، وفاضي لو مفيش مستخدم مسجل
  private basketId: string = null;

  constructor(private http: HttpClient, private router: Router,
    private toastr: ToastrService, private accountService: AccountService) {
    // مفتاح قديم من النسخة السابقة، مش مستخدم دلوقتي
    localStorage.removeItem('basket_id');

    this.accountService.currentUser$.subscribe(user => {
      if (user && user.email) {
        this.basketId = 'basket-' + user.email.toLowerCase();
        this.loadUserBasket().subscribe(
          () => this.addPendingItem(),
          () => this.addPendingItem()
        );
      } else {
        this.basketId = null;
        this.clearLocalBasket();
      }
    });
  }

  createPaymentIntent() {
    return this.http.post(this.baseUrl + 'payments/' + this.getCurrentBasketValue().id, {})
      .pipe(
        map((basket: IBasket) => {
          this.basketSource.next(basket);
          console.log(this.getCurrentBasketValue());
        })
      )
  }
  
  setShippingPrice(deliveryMethod: IDeliveryMethod) {
    this.shipping = deliveryMethod.cost;
    const basket = this.getCurrentBasketValue();
    basket.deliveryMethodId = deliveryMethod.id;
    basket.shippingPrice = deliveryMethod.cost;
    this.calculateTotals();
    this.setBasket(basket);
  }
  
  getBasket(id: string) {
    return this.http.get(this.baseUrl + 'baskets?id=' + id)
      .pipe(
        map((basket: IBasket) => {
          this.basketSource.next(basket);
          this.shipping = basket.shippingPrice ?? 0;
          this.calculateTotals();
        })
      )
  }

  // تحميل باسكت المستخدم الحالي (لو مفيش مستخدم ما بيعمل حاجة)
  loadUserBasket(): Observable<void> {
    if (!this.basketId) {
      return of(undefined) as Observable<void>;
    }
    return this.getBasket(this.basketId);
  }

  setBasket(basket: IBasket) {
    return this.http.post(this.baseUrl + 'baskets', basket).subscribe((response: IBasket) => {
      this.basketSource.next(response);
      this.calculateTotals();
    }, error => {
      console.log(error);
    })
  }

  getCurrentBasketValue() {
    return this.basketSource.value;
  }

  // يُستخدم من أزرار Add to basket: لو المستخدم مش مسجل يحفظ المنتج ويوجّه للـ Login
  requestAddItem(item: IProduct, quantity = 1) {
    if (this.basketId) {
      this.addItemToBasket(item, quantity);
      return;
    }

    try {
      sessionStorage.setItem(this.pendingKey, JSON.stringify({ product: item, quantity }));
    } catch (e) {
      console.log(e);
    }
    this.toastr.info('Please log in to add items to your basket');
    this.router.navigate(['/account/login'], { queryParams: { returnUrl: this.router.url } });
  }

  addItemToBasket(item: IProduct, quantity = 1) {
    if (!this.basketId) {
      return;
    }
    const add = () => {
      const itemToAdd: IBasketItem = this.mapProductItemToBasketItem(item, quantity);
      const basket = this.getCurrentBasketValue() ?? this.createBasket();
      basket.items = this.addOrUpdateItem(basket.items, itemToAdd, quantity);
      this.setBasket(basket);
    };

    // لو الباسكت لسه ماتحملش من السيرفر، حمّله الأول عشان ما نكتبش فوقه
    if (this.getCurrentBasketValue()) {
      add();
    } else {
      this.loadUserBasket().subscribe(add, add);
    }
  }

  incrementItemQuantity(item: IBasketItem) {
    const basket = this.getCurrentBasketValue();
    const foundItemIndex = basket.items.findIndex(x => x.id === item.id);
    basket.items[foundItemIndex].quantity++;
    this.setBasket(basket);
  }

  decrementItemQuantity(item: IBasketItem) {
    const basket = this.getCurrentBasketValue();
    const foundItemIndex = basket.items.findIndex(x => x.id === item.id);
    if (basket.items[foundItemIndex].quantity > 1) {
      basket.items[foundItemIndex].quantity--;
      this.setBasket(basket);
    } else {
      this.removeItemFromBasket(item);
    }
  }

  removeItemFromBasket(item: IBasketItem) {
    const basket = this.getCurrentBasketValue();
    if (basket.items.some(x => x.id === item.id)) {
      basket.items = basket.items.filter(i => i.id !== item.id);
      if (basket.items.length > 0) {
        this.setBasket(basket);
      } else {
        this.deleteBasket(basket); 
      }
    }
  }

  deleteLocalBasket(id: string) {
    this.clearLocalBasket();
  }

  deleteBasket(basket: IBasket) {
    return this.http.delete(this.baseUrl + 'baskets?id=' + basket.id).subscribe(() => {
      this.clearLocalBasket();
    }, error => {
      console.log(error);
    })
  }

  private clearLocalBasket() {
    this.basketSource.next(null);
    this.basketTotalSource.next(null);
    this.shipping = 0;
  }

  // إضافة المنتج اللي كان المستخدم عايزه قبل ما يسجل دخول
  private addPendingItem() {
    let pending: { product: IProduct, quantity: number } = null;
    try {
      const raw = sessionStorage.getItem(this.pendingKey);
      sessionStorage.removeItem(this.pendingKey);
      pending = raw ? JSON.parse(raw) : null;
    } catch (e) {
      console.log(e);
    }
    if (!pending || !pending.product) {
      return;
    }
    this.addItemToBasket(pending.product, pending.quantity || 1);
    this.toastr.success('Item added to your basket');
  }

  private calculateTotals() {
    const basket = this.getCurrentBasketValue();
    const shipping = this.shipping;
    const subtotal = basket.items.reduce((a, b) => (b.price * b.quantity) + a, 0);
    const total = subtotal + shipping;
    this.basketTotalSource.next({shipping, total, subtotal});
  }

  private addOrUpdateItem(items: IBasketItem[], itemToAdd: IBasketItem, quantity: number): IBasketItem[] {
    const index = items.findIndex(i => i.id === itemToAdd.id);
    if (index === -1) {
      itemToAdd.quantity = quantity;
      items.push(itemToAdd);
    } else {
      items[index].quantity += quantity;
    }
    return items;
  }

  private createBasket(): IBasket {
    const basket = new Basket();
    basket.id = this.basketId;
    return basket;
  }

  private mapProductItemToBasketItem(item: IProduct, quantity: number): IBasketItem {
    return {
      id: item.id,
      productName: item.name,
      price: item.price,
      pictureUrl: item.pictureUrl,
      quantity,
      brand: item.productBrand,
      type: item.productType
    }
  }
}