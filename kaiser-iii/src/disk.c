#include "save.h"
#include <cbm.h>
#include <string.h>

static char filename[24],message[48];
static struct cbm_dirent entry;

/* A full 1541 can reject creation before a data channel exists. Check space
   after storage_save has removed ONLY the inactive generation. */
static U8 room_for(U16 size)
{
    U8 result;
    if(cbm_opendir(3,8)) { cbm_closedir(3); return IO_DEVICE; }
    do { result=cbm_readdir(3,&entry); } while(result==0);
    cbm_closedir(3);
    if(result!=2) return IO_WRITE;
    return entry.size<(size+253U)/254U ? IO_FULL : IO_OK;
}
static U8 device_status(void)
{
    int n;
    U8 code;
    n=cbm_read(15,message,47);
    if(n<2) return IO_DEVICE;
    code=(message[0]-'0')*10+message[1]-'0';
    if(code<2) return IO_OK;
    if(code==62) return IO_MISSING;
    if(code==26) return IO_PROTECTED;
    if(code==72) return IO_FULL;
    if(code==74) return IO_DEVICE;
    return IO_WRITE;
}
U8 disk_read(const char *name, U8 *data, U16 size)
{
    int n,extra;
    U8 err,byte;
    strcpy(filename,"0:"); strcat(filename,name); strcat(filename,",s,r");
    if(cbm_open(15,8,15,"")) { cbm_close(15); return IO_DEVICE; }
    if(cbm_open(2,8,2,filename)) { cbm_close(2); cbm_close(15); return IO_DEVICE; }
    err=device_status();
    if(err) { cbm_close(2); cbm_close(15); return err; }
    n=cbm_read(2,data,size);
    extra=cbm_read(2,&byte,1);
    cbm_close(2);
    err=device_status();
    cbm_close(15);
    if(err) return err;
    return n==(int)size && extra==0 ? IO_OK : IO_CORRUPT;
}
U8 disk_write(const char *name, const U8 *data, U16 size)
{
    int n;
    U8 err;
    err=room_for(size);
    if(err) return err;
    strcpy(filename,"0:"); strcat(filename,name); strcat(filename,",s,w");
    if(cbm_open(15,8,15,"")) { cbm_close(15); return IO_DEVICE; }
    if(cbm_open(2,8,2,filename)) { cbm_close(2); cbm_close(15); return IO_DEVICE; }
    err=device_status();
    if(err) { cbm_close(2); cbm_close(15); return err; }
    n=cbm_write(2,data,size);
    /* Preserve write errors before CLOSE can reset the DOS status. Also
       inspect CLOSE, which flushes the final sector and directory entry. */
    err=device_status();
    cbm_close(2);
    if(!err) err=device_status();
    cbm_close(15);
    if(err) return err;
    return n==(int)size ? IO_OK : IO_WRITE;
}
U8 disk_remove(const char *name)
{
    U8 err;
    strcpy(filename,"s0:"); strcat(filename,name);
    if(cbm_open(15,8,15,filename)) { cbm_close(15); return IO_DEVICE; }
    err=device_status(); cbm_close(15);
    return err;
}
