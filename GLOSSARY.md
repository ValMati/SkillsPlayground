# Equipment Lending

Lets team members borrow shared equipment (test laptops, phones, books), queue for or reserve what is not free, and lets Managers keep track of what is out and what is late.

## Inventory

**Item**:
A kind of thing that can be borrowed, as people ask for it, such as a book title or a phone model. Waitlists and Reservations are always for an Item. Spanish: _artículo_.
_Avoid_: Product, asset, resource

**Copy**:
One physical, individually identifiable unit of an Item. A Loan records which Copy was handed over. Spanish: _ejemplar_.
_Avoid_: Unit, device, instance

**Identifier**:
The text a Manager gives a Copy to tell it apart from every other Copy, of the same Item or any other, such as what is written on its label. It is kept without leading or trailing spaces and with single spaces inside; kept like that, it is at most 100 characters long. Letter case does not tell two identifiers apart. Spanish: _identificador_.
_Avoid_: Code, serial number, tag

**Category**:
A grouping of Items, such as laptops, phones or books, that sets their Loan Period. Spanish: _categoría_.
_Avoid_: Type, kind, family

## Lending

**Loan**:
A Copy in the hands of a User, from the moment they take it until a Manager confirms its Return. Spanish: _préstamo_.
_Avoid_: Checkout, rental, borrowing

**Loan Period**:
How long a Loan lasts, fixed by the Item's Category; it sets the Loan's due date. Spanish: _duración del préstamo_.
_Avoid_: Term, lending time

**Return**:
The end of a Loan when the Copy comes back, dated when the User handed it in but effective only once a Manager confirms it. Spanish: _devolución_.
_Avoid_: Check-in, drop-off

**Overdue**:
The state of a Loan whose due date has passed without a Return. Spanish: _retrasado_.
_Avoid_: Late, delayed, expired

**Lost**:
The end of a Loan whose Copy will not come back, broken or missing; that Copy leaves the inventory. Spanish: _perdido_.
_Avoid_: Written off, damaged, missing

## Waiting and reserving

**Waitlist**:
The ordered line of Users who want an Item as soon as possible, with no dates of their own. Spanish: _lista de espera_.
_Avoid_: Queue, hold list, "reservation" for this meaning

**Reservation**:
A User's claim on an Item for specific dates, no longer than its Loan Period, accepted only if a Copy is left free once other Reservations and the Waitlist's worst-case use are counted. Spanish: _reserva_.
_Avoid_: Booking, hold, "reserva" for a Waitlist place

**At Risk**:
The state of a Reservation that, in the worst case, may find no Copy free on its start date because of Overdue Loans or retired Copies. Spanish: _en riesgo_.
_Avoid_: Endangered, conflicted, blocked

**Hold**:
A Copy set aside for one User, whose turn has come through the Waitlist or a Reservation, until they collect it or their Pickup Window ends. Spanish: _apartado_.
_Avoid_: Lock, allocation, "reservation" for this meaning

**Pickup Window**:
The fixed number of working days a User has to collect a Copy on Hold for them before they lose their turn. Spanish: _plazo de recogida_.
_Avoid_: Grace period, collection time

## People

**User**:
A team member who can borrow, join Waitlists and make Reservations. Spanish: _usuario_.
_Avoid_: Member, borrower, employee

**Manager**:
A role, held by one or more Users, that oversees the whole inventory and confirms Returns. Spanish: _responsable_.
_Avoid_: Admin, owner, keeper
