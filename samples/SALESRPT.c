/*
 * SALES REPORT
 * Prints the sales, sorted by region, with a total for each one.
 * Build it with: cc SALESRPT.c -o salesrpt
 */
#include <stdio.h>
#include <string.h>

struct sale {
    const char *region;
    const char *item;
    int quantity;
    long price;                     /* in cents */
};

/* Sorted by region, as the report needs them */
static const struct sale sales[] = {
    { "EAST",  "SANDPAPER",   200,   125 },
    { "EAST",  "SCREWDRIVER",  15,   750 },
    { "NORTH", "HAMMER",        5,  1995 },
    { "NORTH", "SCREWDRIVER",  40,   750 },
    { "SOUTH", "HAMMER",       12,  1995 },
    { "SOUTH", "PAINT 5 L",     3, 28900 },
    { "WEST",  "PAINT 5 L",     7, 28900 },
    { "WEST",  "WOOD GLUE",    24,  4550 }
};

static void print_total(const char *text, const char *region, long cents)
{
    printf("%-12s%-32s%11ld.%02ld\n", text, region, cents / 100, cents % 100);
}

int main(void)
{
    const char *last_region = "";
    long region_total = 0;
    long grand_total = 0;
    size_t i;

    printf("%-12s%-22s%8s%16s\n", "REGION", "ITEM", "QUANTITY", "AMOUNT");
    for (i = 0; i < sizeof sales / sizeof sales[0]; i++) {
        const struct sale *s = &sales[i];
        long amount = s->quantity * s->price;

        if (strcmp(s->region, last_region) != 0) {
            if (last_region[0] != '\0')
                print_total("TOTAL", last_region, region_total);
            last_region = s->region;
            region_total = 0;
        }
        region_total += amount;
        grand_total += amount;
        printf("%-12s%-22s%6d%15ld.%02ld\n", s->region, s->item,
               s->quantity, amount / 100, amount % 100);
        /* printf("DEBUG: %s %ld\n", s->item, amount); */
    }
    print_total("TOTAL", last_region, region_total);
    print_total("GRAND TOTAL", "", grand_total);
    return 0;
}
